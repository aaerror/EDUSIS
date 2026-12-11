using Domain.Docentes.Exceptions;
using Domain.Shared;

namespace Domain.Docentes.Puestos;

public sealed class Puesto : Entity
{
	public Guid DocenteID { get; private set; }
	public Posicion Posicion { get; private set; }
	public EstadoPuesto Estado { get; private set; }
	public bool EsEventual { get; private set; }
	public RangoFechas Periodo { get; private set; }


	private Puesto() { }

	private Puesto(Guid puestoID)
		: base(puestoID) { }

	private Puesto(Guid puestoID, Guid docenteID, string estado, string posicion, DateTime desde, DateTime? hasta)
		: this(puestoID)
	{
		var estadoPuesto = Enumerados.Convertir<EstadoPuesto>(estado, valor => new EstadoPuestoInexistenteException(valor));

		// Inactivo sólo se alcanza rescindiendo; un alta que naciera inactiva o en suspenso
		// saltearía las guardas de Rescindir.
		if (estadoPuesto is not (EstadoPuesto.Pendiente or EstadoPuesto.Activo))
		{
			throw new EstadoInicialPuestoInvalidoException(estado);
		}

		DocenteID = docenteID;
		Estado = estadoPuesto;

		EstablecerPosicion(posicion);

		// Un alta activa registra un cargo que el docente ya ejerce: su inicio es, casi siempre,
		// anterior a hoy (docente con antigüedad). Exigirle "no empezó todavía" junto con "ya inició"
		// dejaba como único inicio posible el día de la carga. El piso es el alta del docente, que
		// controla Docente.AsignarCargoDocente.
		if (Estado == EstadoPuesto.Activo)
		{
			AsignarPeriodo(desde, hasta);
		}
		else
		{
			EstablecerPeriodo(desde, hasta);
		}

		// Un alta activa con inicio futuro quedaba trabada: no se podía rescindir (no inició) ni
		// eliminar (no está pendiente). Lo que empieza después de hoy pasa por Activar.
		if (Estado == EstadoPuesto.Activo && !Periodo.HaIniciado())
		{
			throw new AltaActivaConInicioFuturoException();
		}

		// Con inicio pasado admitido, un eventual podía nacer activo y ya vencido: quedaba trabado,
		// sin poder rescindirse (no está vigente) y ocupando la posición.
		if (Estado == EstadoPuesto.Activo && Periodo.HaFinalizado())
		{
			throw new AltaActivaFinalizadaException();
		}
	}

	internal Puesto(Guid docenteID, string estado, string posicion, DateTime desde, DateTime? hasta)
		: this(Guid.NewGuid(), docenteID, estado, posicion, desde, hasta) { }

	/// <summary>
	/// Único punto de conversión de la posición: lo usan el alta, la modificación y
	/// <c>Docente</c>, que necesita la posición tipada para validar unicidad antes de crear el
	/// puesto. Si cada llamador parseara por su cuenta, el primero en fallar decidiría la
	/// excepción y la guarda de posición vacía quedaría inalcanzable.
	/// </summary>
	internal static Posicion ConvertirPosicion(string posicion)
	{
		if (string.IsNullOrWhiteSpace(posicion))
		{
			throw new PosicionPuestoRequeridaException();
		}

		return Enumerados.Convertir<Posicion>(posicion, valor => new PosicionInexistenteException(valor));
	}

	private void EstablecerPosicion(string nuevaPosicion)
	{
		Posicion = ConvertirPosicion(nuevaPosicion);
	}

	/// <summary>
	/// Regla de alta y de modificación de un puesto <strong>pendiente</strong>: no se carga un período que ya empezó.
	/// </summary>
	private void EstablecerPeriodo(DateTime desde, DateTime? hasta)
	{
		if (Reloj.Hoy > desde.Date)
		{
			throw new InicioPuestoPasadoException(nameof(desde));
		}

		AsignarPeriodo(desde, hasta);
	}

	private void AsignarPeriodo(DateTime desde, DateTime? hasta)
	{
		Periodo = !hasta.HasValue ? RangoFechas.Create(desde) : RangoFechas.Create(desde, hasta.Value);
		EsEventual = hasta.HasValue;
	}

	internal void ActualizarPuestoDocente(string posicion, DateTime desde, DateTime? hasta)
	{
		EstablecerPosicion(posicion);
		EstablecerPeriodo(desde, hasta);
	}

	/// <summary>
	/// Confirma el puesto: lo pasa de eventual a por tiempo indeterminado.
	/// </summary>
	/// <remarks>
	/// Las guardas lanzan las excepciones propias del módulo y no <c>ArgumentException</c> del BCL:
	/// la regla "no se confirma un puesto que ya está confirmado" la nombra
	/// <c>DocenteConfirmadoEnCargoDocenteException</c>.
	/// </remarks>
	internal void EstablecerComoPuestoFijo()
	{
		if (!EstaActivo())
		{
			throw new PuestoDocenteInactivoException(MotivoInactivo());
		}

		if (!EsEventual)
		{
			throw new DocenteConfirmadoEnCargoDocenteException(nameof(EsEventual));
		}

		// Sin pasar por EstablecerPeriodo: un puesto activo ya inició, casi siempre antes de hoy,
		// y la regla "no se carga un período que ya empezó" rechazaría toda confirmación posterior
		// al primer día. Confirmar conserva el inicio y sólo quita la fecha de fin.
		AsignarPeriodo(Periodo.FechaInicio, null);
	}

	/// <summary>
	/// Transición Pendiente → Activo: la toma de posesión del cargo.
	/// </summary>
	/// <remarks>
	/// Sólo dentro del período: antes del inicio el docente todavía no puede asumir, y un eventual
	/// vencido sin haberse activado ya no tiene cargo que tomar (se elimina, sigue pendiente).
	/// </remarks>
	internal void Activar()
	{
		if (Estado != EstadoPuesto.Pendiente)
		{
			throw new PuestoDocenteNoPendienteException();
		}

		if (!EstaActivo())
		{
			throw new PuestoDocenteInactivoException(MotivoInactivo());
		}

		Estado = EstadoPuesto.Activo;
	}

	/// <summary>
	/// Transición Activo → Inactivo. Sin fecha, el puesto se cierra hoy.
	/// </summary>
	/// <remarks>
	/// Antes, sin fecha y con el período fuera de vigencia, no hacía nada en silencio; y con fecha
	/// no miraba el estado. Rescindir un eventual ya vencido sin fecha le habría corrido el fin a
	/// hoy, extendiéndolo. Una fecha de fin anterior al inicio la rechaza <see cref="RangoFechas"/>.
	/// </remarks>
	internal void Rescindir(DateTime? fechaFin)
	{
		if (Estado == EstadoPuesto.Inactivo)
		{
			throw new PuestoDocenteSinAsignarException();
		}

		if (Estado != EstadoPuesto.Activo)
		{
			throw new RescisionPuestoNoActivoException(Estado.ToString());
		}

		// Un eventual activo cuya fecha de fin ya pasó quedaba trabado: no se podía rescindir (no
		// está vigente) y seguía ocupando su posición. Se cierra conservando su fin, que es el real;
		// la fecha pedida se ignora porque correrla extendería o acortaría un período ya cumplido.
		if (Periodo.HaFinalizado())
		{
			Estado = EstadoPuesto.Inactivo;
			return;
		}

		if (!EstaActivo())
		{
			throw new PuestoDocenteInactivoException(MotivoInactivo());
		}

		Estado = EstadoPuesto.Inactivo;
		Periodo = Periodo.ActualizarFechaFin(fechaFin ?? Reloj.Hoy);
	}

	/// <summary>
	/// El puesto ocupa su posición: está pendiente, o activo y sin haber vencido.
	/// </summary>
	internal bool OcupaPosicion() =>
		Estado == EstadoPuesto.Pendiente
		|| (Estado == EstadoPuesto.Activo && !Periodo.HaFinalizado());

	/// <summary>
	/// El cargo está en ejercicio hoy: activo y dentro de su período.
	/// </summary>
	public bool EstaEnEjercicio() =>
		Estado == EstadoPuesto.Activo && Periodo.EstaVigente();

	public bool EstaActivo() =>
		Periodo.EstaVigente();

	/// <summary>
	/// Pendiente con el inicio ya alcanzado: el docente tendría que haber tomado posesión y nadie
	/// lo activó. Incluye al eventual que venció sin activarse, que hay que eliminar.
	/// </summary>
	public bool EstaPendienteDeActivar() =>
		Estado == EstadoPuesto.Pendiente && Periodo.HaIniciado();

	/// <summary>
	/// Pendiente con inicio posterior a hoy: todavía no corresponde activarlo.
	/// </summary>
	public bool EstaPendienteAFuturo() =>
		Estado == EstadoPuesto.Pendiente && !Periodo.HaIniciado();

	/// <summary>
	/// Por qué un puesto está fuera de vigencia. Se discrimina en lugar de leer FechaFin a ciegas:
	/// interpolar <c>Periodo.FechaFin.Value</c> daría por hecho que un puesto no vigente es un
	/// puesto finalizado, y uno por tiempo indeterminado que todavía no inició tiene FechaFin nulo
	/// (la guarda moría con InvalidOperationException en vez de con su propia excepción).
	/// </summary>
	private string MotivoInactivo() =>
		Periodo.HaFinalizado()
			? $"finalizó el {Periodo.FechaFin!.Value.EnFormatoLargo()}"
			: $"todavía no inició, comienza el {Periodo.FechaInicio.EnFormatoLargo()}";
}