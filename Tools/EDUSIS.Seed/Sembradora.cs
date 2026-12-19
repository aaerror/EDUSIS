using Bogus;
using Core.ServicioCatedras;
using Core.ServicioDocentes;
using Core.ServicioSeguridad;
using Domain.Catedras;
using Domain.Catedras.Horarios;
using Domain.Catedras.SituacionesRevista;
using Domain.Curriculas;
using Domain.Cursos;
using Domain.Divisiones;
using Domain.Docentes;
using Domain.Docentes.Puestos;
using Domain.Licencias;
using Domain.Materias;
using Domain.Personas;
using Domain.Personas.Domicilios;
using Domain.Shared;
using Domain.Usuarios;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Infrastructure;
using Microsoft.Extensions.Logging;

namespace EDUSIS.Seed;

/// <summary>
/// Puebla la base con la escuela demo completa.
/// </summary>
/// <remarks>
/// Tres capas que conviene no mezclar, y que el plan separó a propósito:
/// <list type="bullet">
///   <item><b>Referencia</b> (<c>rol</c>, <c>ciclo_lectivo</c>): ya la siembra <c>HasData</c> en la migración. Acá sólo se <em>adjunta</em>.</item>
///   <item><b>Construcción</b>: los builders de <c>EDUSIS.TestSupport.Domain</c>, que usan los constructores públicos del dominio y por lo tanto validan invariantes y encolan eventos igual que producción.</item>
///   <item><b>Volumen</b>: Bogus con locale <c>es</c> y semilla fija, sólo para nombres, domicilios y fechas.</item>
/// </list>
/// Las identidades únicas (DNI, CUIL, legajos y el sufijo del correo) <strong>no</strong> salen de Bogus sino de
/// contadores: el dominio y la base exigen unicidad, y un generador aleatorio la rompe por
/// colisión tarde o temprano, de forma intermitente y por lo tanto difícil de diagnosticar.
/// </remarks>
internal sealed partial class Sembradora
{
	#region Parámetros del dataset
	/// <summary>
	/// Profesores sin cátedra propia. Sólo revistan como suplentes, que es lo que los ubica en el
	/// régimen de licencias de suplentes: lo decide el cargo de mayor jerarquía.
	/// </summary>
	private const int PROFESORES_SUPLENTES = 4;

	private const int DIVISIONES_POR_PRECEPTOR = 2;

	/// <summary>Una de cada tantas cátedras tuvo antes a otro docente.</summary>
	private const int CATEDRAS_POR_RECAMBIO = 15;

	/// <summary>Horas que una cátedra ocupa por día mientras haya otros días libres.</summary>
	private const int HORAS_POR_DIA = 2;

	/// <summary>Contraseña de todos los usuarios sembrados. Es un dataset de demo, no un entorno real.</summary>
	internal const string PASSWORD_DEMO = "Edusis2026";

	/// <summary>Hora cátedra, en minutos. <c>Horario</c> exige múltiplo de 5 y no menos de 30.</summary>
	private const int MINUTOS_HORA_CATEDRA = 40;
	#endregion

	private readonly EdusisDBContext _contexto;
	private readonly IUnitOfWork _unidadDeTrabajo;
	private readonly IServicioSeguridad _seguridad;
	private readonly IServicioDocente _servicioDocente;
	private readonly IServicioCatedra _servicioCatedra;
	private readonly ILogger<Sembradora> _logger;
	private readonly Faker _faker = new("es");

	#region Secuencias de identidad
	private int _siguienteDocumento = 25_000_000;
	private int _siguienteLegajoDocente = 100_200;
	private int _siguienteLegajoAlumno = 1;
	private int _siguienteEmail = 1;
	#endregion

	#region Ocupación horaria
	// Una división no puede tener dos cátedras en el mismo slot, y un docente no puede estar en
	// dos aulas a la vez. Ninguna de las dos reglas vive en un agregado (son de las que el plan
	// resuelve "con consulta a repositorio más restricción en BD"), así que el seeder tiene que
	// respetarlas por su cuenta o produciría un dataset que la app rechazaría al editarlo.
	private readonly HashSet<(Guid Division, Dia Dia, TimeOnly Hora)> _ocupacionDeDivision = new();
	private readonly HashSet<(Guid Docente, Dia Dia, TimeOnly Hora)> _ocupacionDeDocente = new();
	#endregion


	/// <remarks>
	/// Recibe el <see cref="EdusisDBContext"/> además del <see cref="IUnitOfWork"/> porque
	/// adjuntar los roles al <c>ChangeTracker</c> (§C del plan) es una operación de EF que la
	/// unidad de trabajo no expone, y con razón: <c>IUnitOfWork</c> vive en <c>Domain</c> y no
	/// conoce EF. Ambos se resuelven del mismo scope, así que son el mismo contexto.
	/// </remarks>
	public Sembradora(
		EdusisDBContext contexto,
		IUnitOfWork unidadDeTrabajo,
		IServicioSeguridad seguridad,
		IServicioDocente servicioDocente,
		IServicioCatedra servicioCatedra,
		ILogger<Sembradora> logger)
	{
		_contexto = contexto;
		_unidadDeTrabajo = unidadDeTrabajo;
		_seguridad = seguridad;
		_servicioDocente = servicioDocente;
		_servicioCatedra = servicioCatedra;
		_logger = logger;
	}

	public async Task<ResumenDeSiembra> SembrarAsync()
	{
		AdjuntarDatosDeReferencia();

		var docentes = await SembrarDocentesAsync();
		var cursos = await SembrarCursosAsync(docentes);
		var catedras = await SembrarCatedrasAsync(cursos, docentes);
		var licencias = await SembrarLicenciasAsync(docentes, catedras);
		var alumnado = await SembrarAlumnadoAsync(cursos);
		var planillas = await SembrarPlanillasAsync(cursos, alumnado.Cursantes, docentes);
		var usuarios = await SembrarUsuariosAsync(docentes);

		await VerificarCasosDelPersonalAsync();

		return new ResumenDeSiembra(
			Docentes: docentes.Todos.Count,
			Alumnos: alumnado.Alumnos.Count,
			Cursos: cursos.Count,
			Curriculas: cursos.Sum(curso => curso.CantidadDeCurriculas),
			Materias: cursos.Sum(curso => curso.CantidadDeMaterias),
			Divisiones: cursos.Sum(curso => curso.Divisiones.Count),
			Catedras: catedras.Count,
			HorariosAsignados: catedras.Sum(catedra => catedra.HorasAsignadas),
			HorariosSinAsignar: catedras.Sum(catedra => catedra.HorasSinAsignar),
			CatedrasSinDocente: catedras.Count(catedra => catedra.SituacionEnFuncionesID is null),
			Licencias: licencias.Count,
			Cursantes: alumnado.Cursantes.Count,
			Calificaciones: alumnado.Cursantes.Sum(cursante => cursante.Calificaciones.Count),
			Planillas: planillas.Count,
			Cuentas: usuarios);
	}

	#region Capa de referencia
	/// <summary>
	/// Adjunta los seis roles al <c>ChangeTracker</c> como <c>Unchanged</c> antes de que
	/// cualquier <see cref="Usuario"/> los referencie.
	/// </summary>
	/// <remarks>
	/// Es el patrón que evita la trampa del §C del plan. <c>Rol.Admin</c> y sus hermanos son
	/// <c>static readonly</c>: si un <see cref="Usuario"/> los agrega y el contexto no sabe que
	/// ya existen en la base, EF los descubre como <c>Added</c> e intenta
	/// <c>INSERT INTO rol</c>, que choca con la PK que sembró <c>HasData</c>. Adjuntarlos primero
	/// hace que EF inserte únicamente las filas de <c>usuario_rol</c>.
	/// </remarks>
	private void AdjuntarDatosDeReferencia()
	{
		_contexto.AttachRange(Rol.Admin,
							  Rol.Direccion,
							  Rol.Docente,
							  Rol.Secretaria,
							  Rol.Preceptoria,
							  Rol.SecretariaAcademica);
	}
	#endregion

	#region Docentes
	private async Task<PlantelDocente> SembrarDocentesAsync()
	{
		// Un plantel con la forma de una escuela: una conducción chica, un preceptor cada
		// dos divisiones y los profesores que pide el reparto de cátedras por área.
		var directivos = ConstruirDocentes(cantidad: 2, Posicion.Directivo);
		var secretarias = ConstruirDocentes(cantidad: 2, Posicion.Secretaria);
		var preceptores = ConstruirDocentes(
			cantidad: (EscuelaDemo.Cursos.Sum(curso => curso.Divisiones.Count) + 1) / DIVISIONES_POR_PRECEPTOR,
			Posicion.Preceptor);
		var titulares = ConstruirDocentes(EscuelaDemo.RepartoDeCatedras().Max() + 1, Posicion.Profesor);
		var suplentes = ConstruirDocentes(PROFESORES_SUPLENTES, Posicion.Profesor);

		var desafectado = ConstruirDocenteDesafectado();

		var todos = directivos
			.Concat(secretarias)
			.Concat(preceptores)
			.Concat(titulares)
			.Concat(suplentes)
			.Concat(ConstruirDocentesConSituacionesParticulares())
			.Append(desafectado)
			.ToList();

		await _unidadDeTrabajo.Docentes.AgregarRangoAsync(todos);
		await _unidadDeTrabajo.GuardarCambiosAsync();
		_logger.LogInformation("Docentes sembrados: {Cantidad}.", todos.Count);

		return new PlantelDocente(todos, directivos, secretarias, preceptores, titulares, suplentes, desafectado);
	}

	private List<Docente> ConstruirDocentes(int cantidad, Posicion posicion)
	{
		var docentes = new List<Docente>(cantidad);

		for (var i = 0; i < cantidad; i++)
		{
			var fechaAlta = FechaAltaAlAzar();

			docentes.Add(NuevoDocente(fechaAlta)
				// Estado "Activo" y NO el "Pendiente" del builder por omisión:
				// DocenteRepository.BuscarSegunPosicionAsync filtra por
				// `Estado == EstadoPuesto.Activo`, así que un puesto pendiente no aparece en
				// ListarPreceptoresActivosAsync y la pantalla de divisiones quedaría sin
				// preceptores para elegir.
				//
				// El puesto empieza el día del alta: AsignarCargoDocente exige que no sea
				// anterior, y un alta activa admite inicio pasado (sólo el pendiente lo
				// rechaza). Sin fecha de fin queda vigente, que es lo que mira EstaActivo().
				.ConPuesto(posicion.ToString(), nameof(EstadoPuesto.Activo), fechaAlta)
				.Build());
		}

		return docentes;
	}

	/// <summary>
	/// Un docente por cada situación que el índice y las alertas del personal distinguen y que el
	/// plantel regular, todo activo y con un único puesto vigente, no muestra.
	/// </summary>
	/// <remarks>
	/// Van aparte del plantel para no alterar cátedras, divisiones ni cuentas: ninguno de ellos
	/// está designado en ningún lado.
	/// </remarks>
	private List<Docente> ConstruirDocentesConSituacionesParticulares()
	{
		var hoy = DateTime.Today;
		const string ACTIVO = nameof(EstadoPuesto.Activo);
		const string PENDIENTE = nameof(EstadoPuesto.Pendiente);

		var sinPuesto = NuevoDocente(FechaAltaAlAzar()).Build();

		// Empieza hoy y nadie lo activó todavía: un pendiente no admite inicio pasado.
		var pendienteDeActivar = NuevoDocente(FechaAltaAlAzar())
			.ConPuesto(nameof(Posicion.Auxiliar), PENDIENTE, hoy)
			.Build();

		var pendienteAFuturo = NuevoDocente(FechaAltaAlAzar())
			.ConPuesto(nameof(Posicion.Psicologo), PENDIENTE, hoy.AddDays(30))
			.Build();

		// Cumple 65 dentro de seis meses, adentro de Docente.MesesDeAvisoDeJubilacion.
		var altaDelProximoAJubilarse = hoy.AddYears(-25);
		var proximoAJubilarse = NuevoDocente(
				altaDelProximoAJubilarse,
				Sexo.Masculino,
				hoy.AddYears(-65).AddMonths(6))
			.ConPuesto(nameof(Posicion.Auxiliar), ACTIVO, altaDelProximoAJubilarse)
			.Build();

		// Dos puestos vigentes (uno de ellos eventual) y uno ya rescindido.
		var altaConVariosPuestos = hoy.AddYears(-8);
		var conVariosPuestos = NuevoDocente(altaConVariosPuestos)
			.ConPuesto(nameof(Posicion.Auxiliar), ACTIVO, altaConVariosPuestos)
			.ConPuesto(nameof(Posicion.Psicopedagogo), ACTIVO, hoy.AddYears(-4))
			.ConPuesto(nameof(Posicion.Psicologo), ACTIVO, hoy.AddMonths(-3), hoy.AddMonths(6))
			.Build();
		conVariosPuestos.RescindirCargoDocente(
			conVariosPuestos.Puestos.Single(puesto => puesto.Posicion == Posicion.Auxiliar).Id,
			hoy.AddYears(-4));

		return new List<Docente>
		{
			sinPuesto,
			pendienteDeActivar,
			pendienteAFuturo,
			proximoAJubilarse,
			conVariosPuestos
		};
	}

	/// <summary>
	/// Ex docente: dio clases como interino y dejó la escuela hace un año. Se lo desafecta con el
	/// reloj en esa fecha porque <c>Desafectar</c> cierra el período en el día en que corre.
	/// </summary>
	private Docente ConstruirDocenteDesafectado()
	{
		var fechaAlta = DateTime.Today.AddYears(-10);
		var docente = NuevoDocente(fechaAlta)
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), fechaAlta)
			.Build();

		using var _ = Reloj.Fijar(new RelojFijo(DateTime.Today.AddYears(-1)));
		docente.Desafectar();

		return docente;
	}

	private DocenteBuilder NuevoDocente(DateTime fechaAlta)
	{
		var sexo = _faker.PickRandom<Sexo>();

		return NuevoDocente(fechaAlta, sexo, FechaDeNacimientoPara(EdadDocenteEnActividad(sexo)));
	}

	private DocenteBuilder NuevoDocente(DateTime fechaAlta, Sexo sexo, DateTime fechaNacimiento) =>
		new DocenteBuilder()
			.ConDatosPersonales(DatosPersonalesDe(sexo, fechaNacimiento))
			.ConDomicilio(DomicilioAlAzar())
			.ConEmail(EmailAlAzar())
			.ConTelefono(TelefonoAlAzar())
			.ConLegajo(SiguienteLegajoDocente())
			.ConCuil(CuilPara(_siguienteDocumento - 1, sexo))
			.ConFechaAlta(fechaAlta);

	private DateTime FechaAltaAlAzar() =>
		DateTime.Today.AddYears(-_faker.Random.Int(1, 15));
	#endregion

	#region Cursos, currículas, materias y divisiones
	/// <summary>
	/// La estructura académica de <see cref="EscuelaDemo"/>: cada curso con su currícula vigente,
	/// las materias de ella y sus divisiones.
	/// </summary>
	/// <remarks>
	/// La currícula vigente empieza con el PRIMER ciclo sembrado y no con el actual: las notas de todos
	/// los ciclos se cargan contra sus materias, y el boletín lee cada ciclo con la currícula que rigió
	/// en él. Por lo mismo, la currícula cerrada es anterior a todos ellos y no tiene notas.
	/// </remarks>
	private async Task<List<CursoSembrado>> SembrarCursosAsync(PlantelDocente plantel)
	{
		var sembrados = new List<CursoSembrado>();
		var curriculas = new List<Curricula>();
		var materias = new List<Materia>();
		var divisionesConPreceptor = 0;

		foreach (var definicion in EscuelaDemo.Cursos)
		{
			var curso = new CursoBuilder()
				.ConGrado(definicion.Grado.ToString())
				.ConNivelEducativo(definicion.Nivel.ToString())
				.Build();

			var vigente = NuevaCurricula(curso, InicioDeClases(PRIMER_CICLO), fin: null);
			var materiasVigentes = NuevasMaterias(vigente, EscuelaDemo.PlanDeEstudios(definicion.Nivel, definicion.Grado));
			curriculas.Add(vigente);
			materias.AddRange(materiasVigentes);

			var planAnterior = EscuelaDemo.PlanAnterior(definicion.Nivel, definicion.Grado);
			if (planAnterior.Count > 0)
			{
				var cerrada = NuevaCurricula(
					curso,
					InicioDeClases(PRIMER_CICLO - 6),
					InicioDeClases(PRIMER_CICLO).AddDays(-1));
				curriculas.Add(cerrada);
				materias.AddRange(NuevasMaterias(cerrada, planAnterior));
			}

			var divisiones = new List<DivisionSembrada>();

			foreach (var divisionDemo in definicion.Divisiones)
			{
				var division = new DivisionBuilder()
					.ConCurso(curso.Id)
					.ConDescripcion(divisionDemo.Letra)
					.Build();

				if (divisionDemo.ConPreceptor)
				{
					var indice = divisionesConPreceptor++ / DIVISIONES_POR_PRECEPTOR;
					division.AsignarPreceptor(plantel.Preceptores[indice].Id);
				}

				divisiones.Add(new DivisionSembrada(divisionDemo, division));
			}

			sembrados.Add(new CursoSembrado(
				curso,
				materiasVigentes,
				divisiones,
				CantidadDeCurriculas: planAnterior.Count > 0 ? 2 : 1,
				CantidadDeMaterias: materiasVigentes.Count + planAnterior.Count));
		}

		await _unidadDeTrabajo.Cursos.AgregarRangoAsync(sembrados.Select(x => x.Curso));
		await _unidadDeTrabajo.GuardarCambiosAsync();
		await _unidadDeTrabajo.Curriculas.AgregarRangoAsync(curriculas);
		await _unidadDeTrabajo.GuardarCambiosAsync();
		await _unidadDeTrabajo.Materias.AgregarRangoAsync(materias);
		await _unidadDeTrabajo.GuardarCambiosAsync();
		await _unidadDeTrabajo.Divisiones.AgregarRangoAsync(sembrados.SelectMany(x => x.Divisiones).Select(x => x.Division));
		await _unidadDeTrabajo.GuardarCambiosAsync();

		_logger.LogInformation(
			"Estructura académica sembrada: {Cursos} cursos, {Curriculas} currículas y {Materias} materias.",
			sembrados.Count,
			curriculas.Count,
			materias.Count);

		return sembrados;
	}

	private static Curricula NuevaCurricula(Curso curso, DateTime inicio, DateTime? fin) =>
		new CurriculaBuilder()
			.ConCurso(curso.Id)
			.ConFechaInicio(inicio)
			.ConFechaFin(fin)
			.Build();

	private static List<Materia> NuevasMaterias(Curricula curricula, IEnumerable<EscuelaDemo.EspacioCurricular> plan) =>
		plan
			.Select(espacio => new MateriaBuilder()
				.ConCurricula(curricula.Id)
				.ConDescripcion(espacio.Descripcion)
				.ConHorasCatedra(espacio.HorasCatedra)
				.Build())
			.ToList();
	#endregion

	#region Cátedras, designaciones y horarios
	private async Task<List<Catedra>> SembrarCatedrasAsync(List<CursoSembrado> cursos, PlantelDocente plantel)
	{
		var catedras = new List<Catedra>();
		var reparto = EscuelaDemo.RepartoDeCatedras();

		// Qué designación hay que poner en funciones en cada cátedra, para aplicarlo DESPUÉS del
		// primer guardado. Ver el comentario de PonerEnFuncionesDeTodasAsync: el mapeo no admite
		// insertar la cátedra y su situación "en funciones" en la misma unidad de trabajo.
		var enFuncionesPorCatedra = new Dictionary<Guid, Guid>();

		foreach (var curso in cursos)
		{
			foreach (var (definicion, division) in curso.Divisiones)
			{
				foreach (var materia in curso.Materias)
				{
					// La cátedra guarda una INSTANTÁNEA de la carga horaria de la materia. Es
					// legítimo porque el dato está congelado con la currícula vigente.
					var catedra = new CatedraBuilder()
						.ConMateria(materia.Id)
						.ConDivision(division.Id)
						.ConCargaHoraria(materia.HorasCatedra)
						.Build();

					var docente = plantel.Titulares[reparto[catedras.Count]];
					var designacion = DesignarOcupante(
						catedra,
						docente,
						plantel.Desafectado,
						indice: catedras.Count,
						restantes: reparto.Count - catedras.Count - 1);

					AsignarHorarios(catedra, division.Id, docente.Id, definicion.Turno, primerDia: catedras.Count);

					if (designacion.HasValue)
					{
						enFuncionesPorCatedra[catedra.Id] = designacion.Value;
					}

					catedras.Add(catedra);
				}
			}
		}

		await _unidadDeTrabajo.Catedras.AgregarRangoAsync(catedras);
		await _unidadDeTrabajo.GuardarCambiosAsync();

		await PonerEnFuncionesDeTodasAsync(catedras, enFuncionesPorCatedra);

		_logger.LogInformation(
			"Cátedras sembradas: {Cantidad} ({Vacantes} sin ocupante vigente).",
			catedras.Count,
			catedras.Count(catedra => catedra.OcupanteVigente() is null));

		return catedras;
	}

	/// <summary>
	/// Designa a quien ocupa la cátedra: un titular, salvo en las tres últimas, que muestran los
	/// casos que un plantel de puros titulares no tiene.
	/// </summary>
	/// <returns>La designación que hay que poner en funciones, o <c>null</c> si la cátedra queda vacante.</returns>
	private static Guid? DesignarOcupante(Catedra catedra, Docente docente, Docente exDocente, int indice, int restantes)
	{
		var hoy = DateTime.Today;

		switch (restantes)
		{
			// Interino vigente, en funciones.
			case 2:
				return catedra.Designar(docente.Id, Cargo.Interino, hoy.AddMonths(-6), hoy.AddMonths(2));
			// Interinato vencido: tiene historia de designaciones y nadie que la ocupe.
			case 1:
				catedra.Designar(docente.Id, Cargo.Interino, hoy.AddMonths(-6), hoy.AddMonths(-1));
				return null;
			// Nunca tuvo docente.
			case 0:
				return null;
		}

		var inicio = docente.Periodo.FechaInicio;

		// Algunas tuvieron antes a otro docente: la lista de designaciones muestra el recambio.
		if (indice % CATEDRAS_POR_RECAMBIO == 0)
		{
			var recambio = hoy.AddYears(-2);
			catedra.Designar(exDocente.Id, Cargo.Interino, recambio.AddYears(-2), recambio.AddDays(-1));
			inicio = inicio > recambio ? inicio : recambio;
		}

		return catedra.Designar(docente.Id, Cargo.Titular, inicio, fechaFin: null);
	}

	/// <summary>
	/// Segundo guardado: recién ahora se marca quién está en funciones en cada cátedra.
	/// </summary>
	/// <remarks>
	/// No es una preferencia de estilo, es una restricción del mapeo.
	/// <c>FK_CATEDRA_SITUACION_REVISTA</c> es una FK compuesta de
	/// <c>(catedra_id, situacion_en_funciones_id)</c> contra la clave alterna de
	/// <c>SituacionRevista</c> (<c>CatedrasConfiguration.cs:64-67</c>), y
	/// <c>FK_SITUACION_REVISTA_CATEDRA</c> va en el sentido contrario. Las dos juntas forman un
	/// <strong>ciclo de claves foráneas</strong>: si la cátedra y su situación "en funciones" se
	/// insertan en el mismo <c>SaveChanges</c>, EF no puede ordenar los comandos y falla con
	/// <c>"circular dependency was detected in the data to be saved"</c>.
	/// <para>
	/// Producción no lo sufre porque <c>ServicioCatedra</c> parte el trabajo en tres casos de uso
	/// con tres <c>GuardarCambiosAsync()</c> (<c>CrearCatedraAsync</c> →
	/// <c>DesignarDocenteAsync</c> → <c>PonerEnFuncionesAsync</c>). El seeder hace lo mismo: deja
	/// la cátedra y la designación guardadas y en una segunda pasada marca las funciones.
	/// </para>
	/// </remarks>
	private async Task PonerEnFuncionesDeTodasAsync(
		List<Catedra> catedras,
		Dictionary<Guid, Guid> enFuncionesPorCatedra)
	{
		foreach (var catedra in catedras)
		{
			if (enFuncionesPorCatedra.TryGetValue(catedra.Id, out var designacion))
			{
				catedra.PonerEnFunciones(designacion);
			}
		}

		_unidadDeTrabajo.Catedras.ModificarRango(catedras);
		await _unidadDeTrabajo.GuardarCambiosAsync();
	}

	/// <summary>
	/// Llena la cátedra con tantos horarios como su carga horaria, tomando el primer slot que
	/// esté libre para la división y para el docente en funciones. Si no queda ninguno, deja la
	/// cátedra con horas sin asignar en lugar de fallar: el dataset sigue siendo válido y el
	/// resumen lo reporta.
	/// </summary>
	/// <remarks>
	/// Reparte la carga en la semana: la primera pasada pone hasta <see cref="HORAS_POR_DIA"/> por
	/// día y la segunda completa donde quede lugar. Cada cátedra arranca por un día distinto: si todas
	/// empezaran el lunes, las últimas de una división chocarían con su docente en los huecos que quedan.
	/// </remarks>
	private void AsignarHorarios(Catedra catedra, Guid divisionID, Guid docenteID, Turno turno, int primerDia)
	{
		foreach (var topeDiario in new[] { HORAS_POR_DIA, int.MaxValue })
		{
			foreach (var (dia, hora) in SlotsDel(turno, primerDia))
			{
				if (catedra.TieneHorasCompletas())
				{
					return;
				}

				var slotDeDivision = (divisionID, dia, hora);
				var slotDeDocente = (docenteID, dia, hora);

				if (_ocupacionDeDivision.Contains(slotDeDivision)
					|| _ocupacionDeDocente.Contains(slotDeDocente)
					|| catedra.Horarios.Count(horario => horario.DiaSemana == dia) >= topeDiario)
				{
					continue;
				}

				catedra.AgregarHorario(new HorarioBuilder()
					.ConTurno(turno)
					.ConDia(dia)
					.ConHoraInicio(hora)
					.ConDuracionHoraCatedra(MINUTOS_HORA_CATEDRA)
					.Build());

				_ocupacionDeDivision.Add(slotDeDivision);
				_ocupacionDeDocente.Add(slotDeDocente);
			}
		}
	}

	/// <summary>
	/// Las horas cátedra de 40 minutos que entran en los límites que fija <c>Horario</c> para cada
	/// turno, en los cinco días hábiles: ocho por día a la mañana y siete a la tarde y a la noche.
	/// </summary>
	private static IEnumerable<(Dia Dia, TimeOnly Hora)> SlotsDel(Turno turno, int primerDia)
	{
		var dias = new[] { Dia.Lunes, Dia.Martes, Dia.Miercoles, Dia.Jueves, Dia.Viernes };
		var (inicio, cantidad) = turno switch
		{
			Turno.Mañana => (new TimeOnly(7, 20), 8),
			Turno.Tarde => (new TimeOnly(13, 0), 7),
			_ => (new TimeOnly(18, 0), 7)
		};

		for (var d = 0; d < dias.Length; d++)
		{
			var dia = dias[(primerDia + d) % dias.Length];

			for (var i = 0; i < cantidad; i++)
			{
				yield return (dia, inicio.AddMinutes(i * MINUTOS_HORA_CATEDRA));
			}
		}
	}
	#endregion

	#region Licencias y suplencias
	/// <summary>
	/// Licencias en los cuatro estados y con las situaciones que la pantalla y las alertas
	/// distinguen, más las suplencias que cubren a los ausentes.
	/// </summary>
	/// <remarks>
	/// <para>
	/// El relevo de las cátedras no se escribe acá: al guardar una licencia aprobada lo hace
	/// <c>LicenciaActivadaEventHandler</c>, y <c>LicenciaFinalizadaEventHandler</c> repone al
	/// docente. Por eso las suplencias van DESPUÉS de ese guardado —el handler sacaría de funciones
	/// al titular, no al suplente— y la finalización en un guardado propio: los dos eventos en el
	/// mismo despacho dejarían el resultado librado al orden en que se publiquen.
	/// </para>
	/// <para>
	/// La superposición y los topes anuales los controla <c>ServicioLicencia</c>, que acá no corre:
	/// las de <see cref="SembrarLicenciasAnterioresAsync"/> son de otro artículo y de otros meses que
	/// las actuales del mismo docente.
	/// </para>
	/// </remarks>
	private async Task<List<Licencia>> SembrarLicenciasAsync(PlantelDocente plantel, List<Catedra> catedras)
	{
		var hoy = DateTime.Today;

		// El primer titular queda afuera: de él cuelga la cuenta docente@edu.ar.
		var titulares = plantel.Titulares.Skip(1).ToList();
		var suplentes = plantel.Suplentes;
		var anteriores = await SembrarLicenciasAnterioresAsync(titulares);

		var enCurso = Solicitar(titulares[0], Articulo.EnfermedadLargoTratamiento, hoy.AddDays(-60), dias: 180, "Tratamiento prolongado.");
		var porVencer = Solicitar(titulares[1], Articulo.EnfermedadCortoTratamiento, hoy.AddDays(-20), dias: 25, "Reposo indicado.");
		var indefinida = Solicitar(titulares[2], Articulo.AccidenteDeTrabajo, hoy.AddDays(-90), dias: 0, "A la espera del alta médica.");
		var reciente = Solicitar(titulares[3], Articulo.MatrimonioPropio, hoy.AddDays(-3), dias: 15, "Acta a presentar.");
		var vencida = Solicitar(titulares[4], Articulo.AtencionDeFamiliar, hoy.AddDays(-14), dias: 10, "Cuidado de familiar a cargo.");
		var finalizada = Solicitar(titulares[5], Articulo.FallecimientoDeHermanoOSuegro, hoy.AddDays(-40), dias: 6, "Acta presentada.");
		var rechazada = Solicitar(titulares[6], Articulo.OtrasCausas, hoy.AddDays(-30), dias: 10, "Motivos particulares.");

		var pendientes = new[]
		{
			Solicitar(titulares[7], Articulo.EnfermedadCortoTratamiento, hoy, dias: 5, "Certificado adjunto."),
			// De resolución académica, y en días hábiles.
			Solicitar(titulares[8], Articulo.Examen, hoy, dias: 3, "Examen final de posgrado."),
			// Régimen de suplentes: ocho días de tope donde el general admite doce.
			Solicitar(suplentes[0], Articulo.FallecimientoDeFamiliarDirecto, hoy.AddDays(-1), dias: 8, "Acta a presentar.", Regimen.Suplente)
		};

		foreach (var licencia in new[] { enCurso, porVencer, indefinida, reciente, vencida, finalizada })
		{
			licencia.AprobarLicencia(licencia.Observacion);
		}

		rechazada.RechazarLicencia("No corresponde al artículo invocado.");

		var licencias = new List<Licencia> { enCurso, porVencer, indefinida, reciente, vencida, finalizada, rechazada };
		licencias.AddRange(pendientes);

		await _unidadDeTrabajo.Licencias.AgregarRangoAsync(licencias);
		await _unidadDeTrabajo.GuardarCambiosAsync();

		finalizada.FinalizarLicencia();
		await _unidadDeTrabajo.GuardarCambiosAsync();

		licencias.AddRange(anteriores);

		// Cubiertas las tres primeras. La reciente tiene suplente designado que todavía no asumió y
		// la vencida no tiene ninguno: son los dos motivos, además de la vacante, por los que una
		// cátedra figura sin docente en funciones.
		await CubrirAsync(catedras, enCurso, suplentes[0], asume: true);
		await CubrirAsync(catedras, porVencer, suplentes[1], asume: true);
		await CubrirAsync(catedras, indefinida, suplentes[2], asume: true);
		await CubrirAsync(catedras, reciente, suplentes[3], asume: false);

		_logger.LogInformation(
			"Licencias sembradas: {Cantidad}. Cátedras sin docente en funciones: {SinDocente}.",
			licencias.Count,
			catedras.Count(catedra => catedra.SituacionEnFuncionesID is null));

		return licencias;
	}

	/// <summary>
	/// Licencias ya terminadas, de meses atrás: dan historial a docentes que hoy tienen otra y a
	/// uno que no tiene ninguna. Van antes que las actuales porque su aprobación releva al docente y
	/// su finalización lo repone.
	/// </summary>
	private async Task<List<Licencia>> SembrarLicenciasAnterioresAsync(List<Docente> titulares)
	{
		var hoy = DateTime.Today;
		var anteriores = new List<Licencia>
		{
			Solicitar(titulares[0], Articulo.AtencionDeFamiliar, hoy.AddDays(-280), dias: 5, "Cuidado de familiar a cargo."),
			Solicitar(titulares[1], Articulo.Examen, hoy.AddDays(-240), dias: 4, "Examen de posgrado."),
			Solicitar(titulares[9], Articulo.EnfermedadCortoTratamiento, hoy.AddDays(-200), dias: 12, "Reposo indicado.")
		};

		anteriores.ForEach(licencia => licencia.AprobarLicencia(licencia.Observacion));
		await _unidadDeTrabajo.Licencias.AgregarRangoAsync(anteriores);
		await _unidadDeTrabajo.GuardarCambiosAsync();

		anteriores.ForEach(licencia => licencia.FinalizarLicencia());
		await _unidadDeTrabajo.GuardarCambiosAsync();

		return anteriores;
	}

	private static Licencia Solicitar(
		Docente docente,
		Articulo articulo,
		DateTime inicio,
		int dias,
		string observacion,
		Regimen regimen = Regimen.General) =>
			new(docente.Id, articulo.ToString(), inicio, dias, observacion, regimen);

	/// <summary>
	/// Designa a un suplente en todas las cátedras del docente de licencia. Uno solo alcanza para
	/// todas sin chocar horarios: hereda los del titular, que ya no se pisan entre sí.
	/// </summary>
	/// <remarks>
	/// Designación y puesta en funciones van en dos guardados por el ciclo de claves foráneas que
	/// explica <see cref="PonerEnFuncionesDeTodasAsync"/>.
	/// </remarks>
	private async Task CubrirAsync(List<Catedra> catedras, Licencia licencia, Docente suplente, bool asume)
	{
		// La suplencia de una licencia sin término necesita igual una fecha de fin.
		var fin = licencia.Periodo.FechaFin ?? DateTime.Today.AddDays(45);
		var suplencias = new Dictionary<Guid, Guid>();
		var cubiertas = new List<Catedra>();

		foreach (var catedra in catedras)
		{
			if (catedra.OcupanteVigente() is not { } ocupante || ocupante.DocenteID != licencia.DocenteID)
			{
				continue;
			}

			suplencias[catedra.Id] = catedra.Designar(
				suplente.Id,
				Cargo.Suplente,
				licencia.Periodo.FechaInicio,
				fin,
				reemplazaA: ocupante.Id);
			cubiertas.Add(catedra);
		}

		_unidadDeTrabajo.Catedras.ModificarRango(cubiertas);
		await _unidadDeTrabajo.GuardarCambiosAsync();

		if (asume)
		{
			await PonerEnFuncionesDeTodasAsync(cubiertas, suplencias);
		}
	}

	/// <summary>
	/// Comprueba, con los mismos casos de uso que consulta la app, que cada alerta del personal y el
	/// listado de cátedras sin docente tengan al menos un caso.
	/// </summary>
	/// <remarks>
	/// Estos casos dependen de umbrales del dominio y de la fecha de hoy: si una regla cambia, el
	/// dataset dejaría de mostrarlos sin ningún error.
	/// </remarks>
	private async Task VerificarCasosDelPersonalAsync()
	{
		var alertas = await _servicioDocente.ConsultarAlertasDocentesAsync();

		var casos = new (string Nombre, int Cantidad)[]
		{
			("puestos pendientes de activar", alertas.PuestosPendientesDeActivar.Count),
			("puestos pendientes a futuro", alertas.PuestosPendientesAFuturo.Count),
			("licencias vencidas", alertas.LicenciasVencidas.Count),
			("licencias por vencer", alertas.LicenciasPorVencer.Count),
			("docentes sin puesto", alertas.SinPuesto.Count),
			("próximos a jubilarse", alertas.ProximosAJubilarse.Count),
			("cátedras sin docente en funciones", await _servicioCatedra.ContarCatedrasSinDocenteEnFuncionesAsync())
		};

		var ausentes = casos.Where(caso => caso.Cantidad == 0).Select(caso => caso.Nombre).ToList();
		if (ausentes.Count > 0)
		{
			throw new InvalidOperationException($"El dataset quedó sin casos de: {string.Join(", ", ausentes)}.");
		}

		_logger.LogInformation(
			"Verificado: {Casos}.",
			string.Join(", ", casos.Select(caso => $"{caso.Nombre} {caso.Cantidad}")));
	}
	#endregion

	#region Usuarios
	/// <summary>
	/// Un usuario por rol y uno con dos, con la misma contraseña (<see cref="PASSWORD_DEMO"/>) y hasheada con
	/// el <c>IServicioSeguridad</c> real, que es el mismo que después valida el login.
	/// </summary>
	private async Task<List<Usuario>> SembrarUsuariosAsync(PlantelDocente plantel)
	{
		// Cada usuario cuelga de un docente real, con el puesto que le corresponde: Usuario exige un
		// DocenteID no vacío y único, y así el perfil que muestra la app tiene datos personales de
		// verdad detrás.
		//
		// Los nombres tienen forma de CORREO porque LoginUsuarioViewModel valida ese campo como email
		// y deja el botón deshabilitado si no lo es, aunque el dominio acepte cualquier string.
		//
		// Una cuenta por rol y una con dos, para ver que los permisos se suman.
		var cuentas = new (string Username, Rol[] Roles, Docente Docente)[]
		{
			("admin@edu.ar", new[] { Rol.Admin }, plantel.Directivos[0]),
			("direccion@edu.ar", new[] { Rol.Direccion }, plantel.Directivos[1]),
			("secretaria@edu.ar", new[] { Rol.Secretaria }, plantel.Secretarias[0]),
			("academica@edu.ar", new[] { Rol.SecretariaAcademica }, plantel.Secretarias[1]),
			("preceptoria@edu.ar", new[] { Rol.Preceptoria }, plantel.Preceptores[0]),
			("docente@edu.ar", new[] { Rol.Docente }, plantel.Titulares[0]),
			("preceptor.docente@edu.ar", new[] { Rol.Preceptoria, Rol.Docente }, plantel.Preceptores[1])
		};

		var usuarios = new List<Usuario>(cuentas.Length);

		foreach (var cuenta in cuentas)
		{
			var credenciales = _seguridad.HashPassword(PASSWORD_DEMO);

			// El constructor que toma List<Rol> y no AgregarRol(string): evita resolver el rol
			// por descripción —que depende de la colación de una columna varchar no unicode— y
			// usa las instancias ya adjuntas al contexto en AdjuntarDatosDeReferencia().
			usuarios.Add(new Usuario(
				cuenta.Docente.Id,
				cuenta.Username,
				credenciales["salt"],
				credenciales["hash"],
				cuenta.Roles.ToList()));
		}

		await _unidadDeTrabajo.Usuarios.AgregarRangoAsync(usuarios);
		await _unidadDeTrabajo.GuardarCambiosAsync();
		_logger.LogInformation("Usuarios sembrados: {Cantidad}.", usuarios.Count);

		await VerificarQueLosUsuariosPuedenIngresarAsync(cuentas.Select(cuenta => cuenta.Username).ToList());

		return usuarios;
	}

	/// <summary>
	/// Relee cada usuario de la base y comprueba que su clave valide y que su rol haya quedado
	/// asociado.
	/// </summary>
	/// <remarks>
	/// Un seeder que informa "4 usuarios sembrados" y deja cuentas con las que no se puede entrar
	/// es peor que uno que falla: el problema aparece recién al intentar usar la app, lejos de su
	/// causa. Esta comprobación recorre el mismo camino que el login —buscar por username, validar
	/// con <c>IServicioSeguridad</c>, leer los roles con <c>Include</c>— y por eso también
	/// verifica de paso que el <c>AttachRange</c> de los roles hizo lo que debía: si hubiera
	/// fallado, acá se leería un usuario sin roles.
	/// </remarks>
	private async Task VerificarQueLosUsuariosPuedenIngresarAsync(IReadOnlyCollection<string> usernames)
	{
		foreach (var username in usernames)
		{
			var usuario = await _unidadDeTrabajo.Usuarios.BuscarPorUsernameAsync(username)
				?? throw new InvalidOperationException(
					$"El usuario '{username}' se sembró pero no se puede releer de la base.");

			using var clave = new System.Net.NetworkCredential(string.Empty, PASSWORD_DEMO).SecurePassword;

			if (!_seguridad.ValidatePassword(clave, usuario.PasswordSalt, usuario.PasswordHash))
			{
				throw new InvalidOperationException(
					$"La clave sembrada para '{username}' no valida: nadie podría iniciar sesión con esa cuenta.");
			}

			if (usuario.Roles.Count == 0)
			{
				throw new InvalidOperationException(
					$"El usuario '{username}' quedó sin roles, así que entraría sin ningún permiso.");
			}
		}

		// La cantidad sale de la lista recorrida: el texto fijo "cuatro" quedó viejo al pasar a seis cuentas.
		_logger.LogInformation(
			"Verificado: las {Cantidad} cuentas validan su clave y tienen su rol asociado.",
			usernames.Count);
	}
	#endregion

	#region Generadores de volumen e identidad
	private DatosPersonalesBuilder DatosPersonalesDe(Sexo sexo, DateTime fechaNacimiento)
	{
		var genero = sexo == Sexo.Femenino ? Bogus.DataSets.Name.Gender.Female : Bogus.DataSets.Name.Gender.Male;

		return new DatosPersonalesBuilder()
			.ConApellidoYNombre(_faker.Name.LastName(), _faker.Name.FirstName(genero))
			.ConDocumento(SiguienteDocumento())
			.ConSexo(sexo)
			.ConFechaNacimiento(fechaNacimiento)
			.ConNacionalidad("Argentina");
	}

	/// <summary>
	/// Fecha de nacimiento de quien hoy tiene <paramref name="edad"/> años cumplidos. Reparte los
	/// cumpleaños en el año: <c>ConEdad</c> los pone a todos en el día de la siembra.
	/// </summary>
	private DateTime FechaDeNacimientoPara(int edad) =>
		DateTime.Today.AddYears(-edad).AddDays(-_faker.Random.Int(0, 364));

	/// <summary>
	/// Edad de un docente en actividad. La jubilatoria es <strong>asimétrica por sexo</strong> (65
	/// los varones, 60 las mujeres), y el tope queda más de un año por debajo para que la alerta de
	/// próximos a jubilarse muestre sólo el caso sembrado a propósito.
	/// </summary>
	private int EdadDocenteEnActividad(Sexo sexo) =>
		_faker.Random.Int(28, sexo == Sexo.Masculino ? 62 : 57);

	/// <summary>Correo con sufijo secuencial: <c>persona.email</c> tiene índice único.</summary>
	private string EmailAlAzar() =>
		_faker.Internet.Email(uniqueSuffix: (_siguienteEmail++).ToString());

	private DomicilioBuilder DomicilioAlAzar() =>
		new DomicilioBuilder()
			.ConCalle(_faker.Address.StreetName())
			.ConAltura(_faker.Random.Int(100, 4999).ToString())
			.ConVivienda(_faker.PickRandom<Vivienda>())
			.ConLocalidad(_faker.Address.City())
			.ConProvincia("Buenos Aires")
			.ConPais("Argentina");

	private string TelefonoAlAzar() =>
		$"11{_faker.Random.Int(10_000_000, 99_999_999)}";

	/// <summary>DNI de 8 dígitos, secuencial: el dominio exige <c>^(\d{7,8})$</c> y la base, unicidad.</summary>
	private string SiguienteDocumento() =>
		(_siguienteDocumento++).ToString();

	/// <summary>Legajo docente de 6 dígitos exactos (<c>^(\d{6})$</c>).</summary>
	private string SiguienteLegajoDocente() =>
		(_siguienteLegajoDocente++).ToString("D6");

	/// <summary>Legajo de alumno con el formato dos letras + cuatro dígitos (<c>^([A-Z]{2}\d{4})$</c>).</summary>
	private string SiguienteLegajoAlumno() =>
		$"AL{_siguienteLegajoAlumno++:D4}";

	/// <summary>
	/// CUIL válido del documento: prefijo 27 para mujeres y 20 para el resto (23 si ese no tiene
	/// verificador), con el dígito verificador calculado.
	/// </summary>
	/// <remarks>
	/// Antes el verificador era un 9 de relleno; desde que <c>Docente</c> lo calcula, un CUIL así se
	/// rechaza.
	/// </remarks>
	private static string CuilPara(int documento, Sexo sexo) =>
		Cuiles.Para(documento.ToString("D8"), sexo == Sexo.Femenino ? "27" : "20");
	#endregion

	#region Tipos de apoyo
	private sealed record PlantelDocente(
		List<Docente> Todos,
		List<Docente> Directivos,
		List<Docente> Secretarias,
		List<Docente> Preceptores,
		List<Docente> Titulares,
		List<Docente> Suplentes,
		Docente Desafectado);

	private sealed record CursoSembrado(
		Curso Curso,
		List<Materia> Materias,
		List<DivisionSembrada> Divisiones,
		int CantidadDeCurriculas,
		int CantidadDeMaterias);

	private sealed record DivisionSembrada(EscuelaDemo.DivisionDemo Definicion, Division Division);
	#endregion
}

/// <summary>Conteos de lo que quedó en la base, para el informe final de la corrida.</summary>
internal sealed record ResumenDeSiembra(
	int Docentes,
	int Alumnos,
	int Cursos,
	int Curriculas,
	int Materias,
	int Divisiones,
	int Catedras,
	int HorariosAsignados,
	int HorariosSinAsignar,
	int CatedrasSinDocente,
	int Licencias,
	int Cursantes,
	int Calificaciones,
	int Planillas,
	IReadOnlyList<Usuario> Cuentas);
