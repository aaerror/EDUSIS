using Domain.Docentes.DomainEvents;
using Domain.Docentes.Exceptions;
using Domain.Docentes.Puestos;
using Domain.Personas;
using Domain.Personas.Domicilios;
using Domain.Shared;
using System.Text.RegularExpressions;

namespace Domain.Docentes;

public sealed class Docente : Persona
{
	private List<Puesto> _puestos = new();

	public string Legajo { get; private set; }
	public string CUIL { get; private set; }
	public RangoFechas Periodo { get; private set; }

	/// <summary>
	/// El legajo está abierto: no tiene fecha de baja. Se deriva de <see cref="Periodo"/>, que es la
	/// única fuente del estado; antes era una columna aparte que <see cref="Desafectar"/> y
	/// <see cref="Reactivar"/> tenían que mantener alineada a mano con la fecha de baja.
	/// </summary>
	public bool Activo => Periodo.FechaFin is null;

	public IReadOnlyCollection<Puesto> Puestos => _puestos.AsReadOnly();


	#region CONSTRUCTOR
	private Docente()
		: base() { }

	/// <remarks>
	/// El alta nace siempre activa: sin fecha de baja y con un alta que no puede ser futura.
	/// </remarks>
	public Docente(string legajo, string cuil, DateTime fechaAlta, DatosPersonales datosPersonales, Domicilio domicilio, string email, string telefono)
		: base(datosPersonales, domicilio, email, telefono)
	{
		ValidarEdadLaboral(datosPersonales);

		if (fechaAlta.Date > Reloj.Hoy)
		{
			throw new FechaAltaDocenteFuturaException(fechaAlta.Date.EnFormatoLargo());
		}

		ValidarLegajo(legajo);
		var cuilNormalizado = NormalizarCuil(cuil, datosPersonales.Documento);

		Legajo = legajo;
		CUIL = cuilNormalizado;
		Periodo = RangoFechas.Create(fechaAlta);
	}
	#endregion

	/// <summary>
	/// Cuántos meses antes de cumplir la edad jubilatoria el docente se informa como próximo a
	/// jubilarse: un año alcanza para planificar su reemplazo.
	/// </summary>
	public const int MesesDeAvisoDeJubilacion = 12;

	/// <summary>
	/// Edad a partir de la cual el docente ya no puede darse de alta ni reactivarse: 65 años los
	/// varones y 60 las mujeres.
	/// </summary>
	/// <remarks>
	/// Única fuente de la regla: la usan la validación del alta y el aviso de próximos a jubilarse.
	/// Antes vivía como dos literales (<c>&gt; 64</c> y <c>&gt; 59</c>) dentro de la validación.
	/// </remarks>
	private static int EdadJubilatoria(Sexo sexo) =>
		sexo.Equals(Sexo.Masculino) ? 65 : 60;

	/// <summary>
	/// Edad para estar en actividad: mayor de edad y por debajo de la edad jubilatoria. La exigen el
	/// alta y la reactivación.
	/// </summary>
	private static void ValidarEdadLaboral(DatosPersonales datosPersonales)
	{
		if (datosPersonales.Edad() < 18)
		{
			throw new DocenteMenorDeEdadException();
		}

		if (datosPersonales.Edad() >= EdadJubilatoria(datosPersonales.Sexo))
		{
			throw new DocenteEnEdadJubilatoriaException();
		}
	}

	/// <summary>
	/// El docente cumple la edad jubilatoria dentro de los próximos
	/// <see cref="MesesDeAvisoDeJubilacion"/> meses, o ya la cumplió y sigue en actividad.
	/// </summary>
	/// <remarks>
	/// Compara la fecha en que cumple la edad, no años enteros: con <c>Edad() + 1</c> a quien le
	/// faltan trece meses entraría o no según el día del año. <c>AddYears</c> lleva el 29 de febrero
	/// al 28 en los años no bisiestos. Un desafectado no tiene nada que planificar.
	/// </remarks>
	public bool EstaProximoAJubilarse()
	{
		var cumpleEdadJubilatoria = DatosPersonales.FechaNacimiento.Date.AddYears(EdadJubilatoria(DatosPersonales.Sexo));

		return Activo && cumpleEdadJubilatoria <= Reloj.Hoy.AddMonths(MesesDeAvisoDeJubilacion);
	}

	/// <summary>
	/// Ningún puesto ocupa una posición: ni pendiente ni activo sin vencer.
	/// </summary>
	public bool NoTienePuestos() =>
		!_puestos.Any(x => x.OcupaPosicion());

	private void ValidarLegajo(string legajoDocente)
	{
		if (!Regex.IsMatch(legajoDocente, @"^(\d{6})$"))
		{
			throw new LegajoDocenteInvalidoException(legajoDocente);
		}
	}

	/// <summary>
	/// Valida el CUIL contra el documento y lo devuelve como 11 dígitos, sin guiones.
	/// </summary>
	/// <remarks>
	/// La expresión anterior no tenía anclas —aceptaba texto antes y después— y admitía cualquier
	/// separador. Además, un CUIL con guiones (13 caracteres) pasaba el dominio y fallaba en SQL
	/// contra la columna de 11. Ahora sólo se admite el guion como separador y se persiste sin él.
	/// El cuerpo es el documento con ceros a la izquierda: un DNI de 7 dígitos lleva un 0 adelante.
	/// Es pública para que Core consulte la unicidad con el mismo texto que se persiste: con el
	/// texto crudo, un CUIL con guiones no encontraba a su duplicado.
	/// </remarks>
	public static string NormalizarCuil(string cuil, string documento)
	{
		//@"^\d{2}-\d{8}-\d{1}$
		if (cuil is null || !Regex.IsMatch(cuil, @"^(20|23|24|27|30|33|34)-?\d{8}-?\d$"))
		{
			throw new CuilDocenteInvalidoException(cuil ?? string.Empty);
		}

		var normalizado = cuil.Replace("-", string.Empty);

		if (normalizado[10] - '0' != DigitoVerificadorCuil(normalizado))
		{
			throw new CuilDocenteInvalidoException(cuil);
		}

		if (normalizado.Substring(2, 8) != (documento ?? string.Empty).PadLeft(8, '0'))
		{
			throw new CuilNoCorrespondeAlDocumentoException(cuil);
		}

		return normalizado;
	}

	/// <summary>
	/// Dígito verificador (módulo 11) de los diez primeros dígitos del CUIL, o -1 si ninguno es válido.
	/// </summary>
	/// <remarks>
	/// Pesos 5,4,3,2,7,6,5,4,3,2. Un resto de 11 da 0; uno de 10 no tiene dígito: AFIP no emite ese
	/// CUIL y cambia el prefijo a 23, 24 o 33, que con el mismo documento sí dan un verificador.
	/// </remarks>
	private static int DigitoVerificadorCuil(string cuil)
	{
		int[] pesos = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };
		var suma = 0;

		for (var i = 0; i < pesos.Length; i++)
		{
			suma += (cuil[i] - '0') * pesos[i];
		}

		var resto = 11 - suma % 11;

		return resto switch
		{
			11 => 0,
			10 => -1,
			_ => resto
		};
	}

	/// <summary>
	/// Corrige legajo, CUIL y documento con las mismas validaciones del alta. La unicidad la
	/// controla Core contra los demás docentes y personas.
	/// </summary>
	/// <remarks>
	/// Van juntos porque el cuerpo del CUIL es el documento: corregir uno sin el otro los
	/// desalinea. Antes ninguno de los tres tenía mutador, y un error de tipeo en el alta sólo se
	/// arreglaba eliminando el legajo, que borra sus licencias y su usuario.
	/// </remarks>
	public void CorregirIdentificacion(string legajo, string cuil, string documento)
	{
		ValidarLegajo(legajo);
		// El documento se valida antes de compararlo con el CUIL, sin asignarlo todavía: si el CUIL
		// no corresponde, el docente queda como estaba.
		var documentoValidado = DatosPersonales.CorregirDocumento(documento).Documento;
		var cuilNormalizado = NormalizarCuil(cuil, documentoValidado);

		CorregirDocumento(documento);
		Legajo = legajo;
		CUIL = cuilNormalizado;
	}

	#region Institucional
	/// <summary>
	/// Baja institucional: cierra el legajo hoy y, con él, sus cargos. Los activos se rescinden con
	/// la fecha de hoy (los ya vencidos conservan su fin) y los pendientes se eliminan, porque nunca
	/// entraron en vigencia.
	/// </summary>
	/// <remarks>
	/// Los puestos son parte de este agregado, así que se cierran acá y no en un handler: antes la
	/// baja dejaba los cargos activos y el docente seguía figurando como preceptor o profesor
	/// disponible. Lo que pertenece a otros agregados (licencias, designaciones, divisiones) lo
	/// resuelve Core con el evento y con sus guardas.
	/// </remarks>
	public void Desafectar()
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		foreach (var activo in _puestos.Where(x => x.Estado == EstadoPuesto.Activo).ToList())
		{
			activo.Rescindir(Reloj.Hoy);
		}

		_puestos.RemoveAll(x => x.Estado == EstadoPuesto.Pendiente);

		Periodo = Periodo.ActualizarFechaFin(Reloj.Hoy);
		AgregarEvento(new DocenteDesafectadoDomainEvent(Id));
	}

	/// <summary>
	/// Reincorpora a un docente desafectado: el legajo vuelve a estar abierto, con su alta original
	/// y sin fecha de baja. Los cargos no vuelven solos: se cargan como cualquier puesto nuevo.
	/// </summary>
	/// <remarks>
	/// La baja era de un solo sentido: un desafectado por error sólo se recuperaba eliminando el
	/// legajo, que borra sus licencias y su usuario. Se vuelve a exigir la edad laboral del alta,
	/// porque el docente pudo alcanzar la edad jubilatoria mientras estuvo de baja.
	/// </remarks>
	public void Reactivar()
	{
		if (Activo)
		{
			throw new DocenteActivoException();
		}

		ValidarEdadLaboral(DatosPersonales);

		Periodo = RangoFechas.Create(Periodo.FechaInicio);
	}

	/// <summary>
	/// Un docente con designaciones vigentes no se elimina: primero se le quitan las designaciones.
	/// </summary>
	/// <remarks>
	/// Molde de <c>Curso.ValidarSePuedeEliminar</c>: <strong>valida y no cambia estado</strong>. Las
	/// designaciones son <c>SituacionRevista</c> de otro agregado (<c>Catedra</c>), así que el conteo
	/// lo aporta el servicio y la regla la decide el docente.
	/// </remarks>
	/// <exception cref="DocenteConDesignacionesVigentesException">Tiene al menos una designación vigente.</exception>
	public void ValidarSePuedeEliminar(int designacionesVigentes)
	{
		if (designacionesVigentes > 0)
		{
			throw new DocenteConDesignacionesVigentesException(Legajo);
		}
	}
	#endregion

	#region PuestoDocente
	private Puesto? BuscarPuestoDocente(Guid puestoID) =>
		_puestos.Where(x => x.Id.Equals(puestoID))
				.FirstOrDefault();

	/// <summary>
	/// La posición ya está tomada por otro puesto pendiente o activo del docente.
	/// </summary>
	/// <remarks>
	/// Antes sólo contaba los activos: se podían cargar dos pendientes de la misma posición y el
	/// rechazo llegaba recién al activar el segundo. <paramref name="excluido"/> deja afuera al
	/// puesto que se está modificando, que si no se encontraría a sí mismo. Un activo ya vencido no
	/// ocupa la posición: si no, la bloqueaba para siempre.
	/// </remarks>
	private bool EsPosicionAsignada(Posicion unaPosicion, Guid? excluido = null) =>
		_puestos.Any(x => x.Id != excluido
					   && x.Posicion.Equals(unaPosicion)
					   && x.OcupaPosicion());

	/// <summary>
	/// El docente está activo y ejerce hoy un puesto de esa posición.
	/// </summary>
	public bool EjercePosicion(Posicion unaPosicion) =>
		Activo && _puestos.Any(x => x.Posicion == unaPosicion && x.EstaEnEjercicio());

	/// <summary>
	/// El docente puede designarse en una cátedra: está activo y ejerce un puesto de Profesor.
	/// Valida sin cambiar estado.
	/// </summary>
	/// <remarks>
	/// La designación vive en <c>Catedra</c>, otro agregado que sólo conoce al docente por Id: la
	/// regla es del docente y la invoca Core antes de designar. Antes bastaba con que el Id
	/// existiera, y se designaba a desafectados o a quien no tenía cargo de profesor.
	/// </remarks>
	public void ValidarPuedeSerDesignadoEnCatedra()
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		if (!EjercePosicion(Posicion.Profesor))
		{
			throw new DocenteSinCargoDeProfesorException(Legajo);
		}
	}

	/// <summary>
	/// El docente puede quedar a cargo de una división: está activo y ejerce un puesto de
	/// Preceptor. Valida sin cambiar estado.
	/// </summary>
	public void ValidarPuedeSerPreceptor()
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		if (!EjercePosicion(Posicion.Preceptor))
		{
			throw new DocenteSinCargoDePreceptorException(Legajo);
		}
	}

	public IEnumerable<Puesto> PuestoDocentesAsignados() =>
		_puestos.Where(x => x.Periodo.EstaVigente())
				.AsEnumerable();

	public void AsignarCargoDocente(string unaPosicion, string unEstado, DateTime fechaInicio, DateTime? fechaFin)
	{
		var posicion = Puesto.ConvertirPosicion(unaPosicion);

		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		if (EsPosicionAsignada(posicion))
		{
			throw new PuestoDocenteAsignadoException(nameof(posicion));
		}

		if (Periodo.FechaInicio > fechaInicio.Date)
		{
			throw new InicioPuestoAnteriorAlAltaDocenteException(nameof(fechaInicio));
		}


		var nuevoPuesto = new Puesto(Id, unEstado, unaPosicion, fechaInicio, fechaFin);
		_puestos.Add(nuevoPuesto);
	}

	public void ModificarCargoDocente(Guid puestoID, string unaPosicion, DateTime fechaInicio, DateTime? fechaFin)
	{
		// Mismas guardas que el alta: sin ellas se editaba el puesto de un docente desafectado y se
		// podía correr el inicio a una fecha anterior a su alta.
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		var puesto = BuscarPuestoDocente(puestoID);
		if (puesto is null)
		{
			throw new PuestoDocenteNoEncontradoException(nameof(puestoID));
		}

		var estado = puesto.Estado;
		if (!estado.Equals(EstadoPuesto.Pendiente))
		{
			throw new PuestoDocenteNoPendienteException();
		}

		var posicion = Puesto.ConvertirPosicion(unaPosicion);

		var asignada = EsPosicionAsignada(posicion, puesto.Id);
		if (asignada)
		{
			throw new PuestoDocenteAsignadoException(nameof(posicion));
		}

		if (Periodo.FechaInicio > fechaInicio.Date)
		{
			throw new InicioPuestoAnteriorAlAltaDocenteException(nameof(fechaInicio));
		}

		puesto.ActualizarPuestoDocente(unaPosicion, fechaInicio, fechaFin);
	}

	public void CambiarEventualidadCargoDocente(Guid posicionID)
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		var puesto = BuscarPuestoDocente(posicionID);
		if (puesto is null)
		{
			throw new PuestoDocenteNoEncontradoException(nameof(posicionID));
		}

		puesto.EstablecerComoPuestoFijo();
	}

	/// <summary>
	/// Toma de posesión de un puesto pendiente. La posición no puede estar ocupada por otro puesto
	/// activo del mismo docente: el alta lo controla, pero entre el alta y la activación pudo
	/// activarse otro de la misma posición.
	/// </summary>
	public void ActivarCargoDocente(Guid puestoID)
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		var puestoDocente = BuscarPuestoDocente(puestoID);
		if (puestoDocente is null)
		{
			throw new PuestoDocenteNoEncontradoException();
		}

		// Se excluye el propio puesto: si ya estuviera activo, la guarda de posición lo encontraría
		// a él y taparía la regla que corresponde (no está pendiente), que valida Activar.
		var posicionOcupada = _puestos.Any(x => x.Id != puestoDocente.Id
											 && x.Posicion.Equals(puestoDocente.Posicion)
											 && x.Estado.Equals(EstadoPuesto.Activo)
											 && x.OcupaPosicion());
		if (posicionOcupada)
		{
			throw new PuestoDocenteAsignadoException();
		}

		puestoDocente.Activar();
	}

	public void RescindirCargoDocente(Guid puestoID, DateTime? fechaFinalizacion)
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		var puestoDocente = BuscarPuestoDocente(puestoID);
		if (puestoDocente is null)
		{
			throw new PuestoDocenteNoEncontradoException();
		}

		puestoDocente.Rescindir(fechaFinalizacion);
	}

	public void EliminarCargoDocente(Guid puestoID)
	{
		if (!Activo)
		{
			throw new DocenteInactivoException();
		}

		var puestoDocente = BuscarPuestoDocente(puestoID);
		if (puestoDocente is null)
		{
			throw new PuestoDocenteNoEncontradoException();
		}

		if (!puestoDocente.Estado.Equals(EstadoPuesto.Pendiente))
		{
			throw new PuestoDocenteNoPendienteException();
		}

		_puestos.Remove(puestoDocente);
	}
	#endregion
}