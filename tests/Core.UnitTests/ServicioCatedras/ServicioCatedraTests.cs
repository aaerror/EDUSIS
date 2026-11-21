using Domain.Curriculas.Exceptions;
using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Requests;
using Core.ServicioCatedras.Exceptions;
using Core.ServicioDocentes.Exceptions;
using Core.ServicioMaterias.Exceptions;
using Core.Shared.Seguridad;
using Core.UnitTests.Infraestructura;
using Domain.Catedras;
using Domain.Catedras.Exceptions;
using Domain.Catedras.Horarios.Exceptions;
using Domain.Catedras.SituacionesRevista;
using Domain.Curriculas;
using Domain.Divisiones;
using Domain.Docentes;
using Domain.Materias;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using EDUSIS.TestSupport.Fakes;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioCatedras;

/// <summary>
/// <see cref="IServicioCatedra"/>: los casos de uso de cátedra (crear, designar, poner/relevar de
/// funciones, establecer fin/finalizar designación, agregar/quitar horario, listados) con camino
/// feliz y de error, más una prueba por cada excepción propia de <c>Core</c>
/// (<see cref="CatedraDuplicadaException"/>, <see cref="ColisionHorariaEnDivisionException"/>,
/// <see cref="DocenteEnDosAulasException"/>): ninguna de esas reglas vive en el agregado.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class ServicioCatedraTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioCatedra _servicio;

	public ServicioCatedraTests()
	{
		_servicio = _host.Resolver<IServicioCatedra>();
	}

	#region Sembrado
	private Curricula SembrarCurriculaVigente()
	{
		var curricula = new CurriculaBuilder().Build();
		_host.UnidadDeTrabajo.CurriculasFake.Sembrar(curricula);
		return curricula;
	}

	private Curricula SembrarCurriculaNoVigente()
	{
		var curricula = new CurriculaBuilder()
			.ConFechaInicio(DateTime.Today.AddYears(-2))
			.ConFechaFin(DateTime.Today.AddYears(-1))
			.Build();
		_host.UnidadDeTrabajo.CurriculasFake.Sembrar(curricula);
		return curricula;
	}

	private Materia SembrarMateria(Guid curriculaID, int horasCatedra = 4)
	{
		var materia = new MateriaBuilder().ConCurricula(curriculaID).ConHorasCatedra(horasCatedra).Build();
		_host.UnidadDeTrabajo.MateriasFake.Sembrar(materia);
		return materia;
	}

	private Division SembrarDivision()
	{
		var division = new DivisionBuilder().Build();
		_host.UnidadDeTrabajo.DivisionesFake.Sembrar(division);
		return division;
	}

	/// <remarks>Con un puesto de Profesor en ejercicio: Core no designa a quien no lo tiene.</remarks>
	private Docente SembrarDocente()
	{
		var docente = new DocenteBuilder().ConPuesto("Profesor", "Activo", DateTime.Today).Build();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		return docente;
	}

	private Catedra SembrarCatedra(Guid materiaID, Guid divisionID, int cargaHoraria = 4)
	{
		var catedra = new CatedraBuilder()
			.ConMateria(materiaID)
			.ConDivision(divisionID)
			.ConCargaHoraria(cargaHoraria)
			.Build();
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(catedra);
		return catedra;
	}
	#endregion

	#region CrearCatedraAsync
	[Fact]
	public async Task CrearCatedraAsync_congela_la_carga_horaria_de_la_materia_y_guarda()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id, horasCatedra: 6);
		var division = SembrarDivision();

		var catedraID = await _servicio.CrearCatedraAsync(new CrearCatedraRequest(materia.Id, division.Id));

		var catedra = _host.UnidadDeTrabajo.CatedrasFake.Elementos.ShouldHaveSingleItem();
		catedra.Id.ShouldBe(catedraID);
		catedra.MateriaID.ShouldBe(materia.Id);
		catedra.DivisionID.ShouldBe(division.Id);
		catedra.CargaHoraria.ShouldBe(6);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task CrearCatedraAsync_con_una_materia_inexistente_lanza_MateriaNoEncontradaException()
	{
		var division = SembrarDivision();

		await Should.ThrowAsync<MateriaNoEncontradaException>(() => _servicio.CrearCatedraAsync(
			new CrearCatedraRequest(Guid.NewGuid(), division.Id)));
	}

	[Fact]
	public async Task CrearCatedraAsync_con_la_curricula_de_la_materia_no_vigente_lanza_CurriculaNoVigente()
	{
		var curricula = SembrarCurriculaNoVigente();
		var materia = SembrarMateria(curricula.Id);
		var division = SembrarDivision();

		await Should.ThrowAsync<CurriculaNoVigenteException>(() => _servicio.CrearCatedraAsync(
			new CrearCatedraRequest(materia.Id, division.Id)));
	}

	[Fact]
	public async Task CrearCatedraAsync_duplicada_para_la_misma_materia_y_division_lanza_CatedraDuplicadaException()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);
		var division = SembrarDivision();
		SembrarCatedra(materia.Id, division.Id);

		await Should.ThrowAsync<CatedraDuplicadaException>(() => _servicio.CrearCatedraAsync(
			new CrearCatedraRequest(materia.Id, division.Id)));
	}
	#endregion

	#region DesignarDocenteAsync
	[Fact]
	public async Task DesignarDocenteAsync_agrega_la_situacion_de_revista_a_la_catedra_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var docente = SembrarDocente();

		var situacionID = await _servicio.DesignarDocenteAsync(
			new DesignarDocenteRequest(catedra.Id, docente.Id, "Titular", DateTime.Today, null, null));

		catedra.SituacionesRevista.ShouldContain(x => x.Id.Equals(situacionID) && x.DocenteID.Equals(docente.Id));
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task DesignarDocenteAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		var docente = SembrarDocente();

		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.DesignarDocenteAsync(
			new DesignarDocenteRequest(Guid.NewGuid(), docente.Id, "Titular", DateTime.Today, null, null)));
	}

	[Fact]
	public async Task DesignarDocenteAsync_con_un_docente_inexistente_lanza_DocenteNoEncontradoException()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		await Should.ThrowAsync<DocenteNoEncontradoException>(() => _servicio.DesignarDocenteAsync(
			new DesignarDocenteRequest(catedra.Id, Guid.NewGuid(), "Titular", DateTime.Today, null, null)));
	}

	[Fact]
	public async Task DesignarDocenteAsync_con_un_cargo_invalido_propaga_CargoInexistenteException()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var docente = SembrarDocente();

		await Should.ThrowAsync<CargoInexistenteException>(() => _servicio.DesignarDocenteAsync(
			new DesignarDocenteRequest(catedra.Id, docente.Id, "Bedel", DateTime.Today, null, null)));
	}
	#endregion

	#region DesignarYPonerEnFuncionesAsync
	[Fact]
	public async Task DesignarYPonerEnFuncionesAsync_designa_pone_en_funciones_y_confirma_la_transaccion()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var docente = SembrarDocente();

		var situacionID = await _servicio.DesignarYPonerEnFuncionesAsync(
			new DesignarDocenteRequest(catedra.Id, docente.Id, "Titular", DateTime.Today, null, null));

		catedra.SituacionEnFuncionesID.ShouldBe(situacionID);
		catedra.DocenteEnFunciones().ShouldBe(docente.Id);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(2);
		_host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBe(new[] { "BeginTransactionAsync", "CommitTransactionAsync" });
	}

	/// <remarks>
	/// El caso que motiva el caso de uso: designar sale bien y poner en funciones no (una
	/// designación que todavía no inició no puede estar en el aula). Antes eran dos llamadas y la
	/// designación quedaba guardada. El fake no deshace el estado en memoria; que la base no
	/// conserve la designación lo verifica <c>DesignacionEnFuncionesTests</c> en E2E.
	/// </remarks>
	[Fact]
	public async Task DesignarYPonerEnFuncionesAsync_si_poner_en_funciones_falla_revierte_la_transaccion()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var docente = SembrarDocente();

		await Should.ThrowAsync<CargoNoVigenteException>(() => _servicio.DesignarYPonerEnFuncionesAsync(
			new DesignarDocenteRequest(catedra.Id, docente.Id, "Titular", DateTime.Today.AddDays(5), null, null)));

		_host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBe(new[] { "BeginTransactionAsync", "RollbackTransactionAsync" });
	}

	/// <remarks>
	/// La guarda va antes de abrir la transacción: si quedara dentro, el rollback sin transacción
	/// iniciada taparía el <c>PermisoDenegadoException</c>.
	/// </remarks>
	[Fact]
	public async Task DesignarYPonerEnFuncionesAsync_sin_GestionarCatedras_lanza_PermisoDenegado_sin_abrir_transaccion()
	{
		using var host = new HostDeServicios(sesion: SesionDePrueba.SinPermisos());

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCatedra>().DesignarYPonerEnFuncionesAsync(null!));

		host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBeEmpty();
	}
	#endregion

	#region PonerEnFuncionesAsync / RelevarDeFuncionesAsync
	[Fact]
	public async Task PonerEnFuncionesAsync_establece_la_situacion_en_funciones_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var situacionID = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today, null);

		await _servicio.PonerEnFuncionesAsync(new PonerEnFuncionesRequest(catedra.Id, situacionID));

		catedra.SituacionEnFuncionesID.ShouldBe(situacionID);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task PonerEnFuncionesAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.PonerEnFuncionesAsync(
			new PonerEnFuncionesRequest(Guid.NewGuid(), Guid.NewGuid())));
	}

	[Fact]
	public async Task RelevarDeFuncionesAsync_saca_al_docente_de_funciones_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var situacionID = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today, null);
		catedra.PonerEnFunciones(situacionID);

		await _servicio.RelevarDeFuncionesAsync(new RelevarDeFuncionesRequest(catedra.Id));

		catedra.SituacionEnFuncionesID.ShouldBeNull();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task RelevarDeFuncionesAsync_sin_nadie_en_funciones_lanza_DocenteSinCargoException()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		var ex = await Should.ThrowAsync<Exception>(() => _servicio.RelevarDeFuncionesAsync(
			new RelevarDeFuncionesRequest(catedra.Id)));

		ex.GetType().Name.ShouldBe("DocenteSinCargoException");
	}
	#endregion

	#region PasarAInterinoAsync / FinalizarDesignacionAsync
	[Fact]
	public async Task PasarAInterinoAsync_le_pone_termino_al_cargo_lo_deja_interino_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var situacionID = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddYears(-1), null);
		var fechaFin = DateTime.Today.AddDays(30);

		await _servicio.PasarAInterinoAsync(new PasarAInterinoRequest(catedra.Id, situacionID, fechaFin));

		var situacion = catedra.SituacionesRevista.Single(x => x.Id.Equals(situacionID));
		situacion.Cargo.ShouldBe(Cargo.Interino);
		situacion.Periodo.FechaFin.ShouldBe(fechaFin);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task PasarAInterinoAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.PasarAInterinoAsync(
			new PasarAInterinoRequest(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today.AddDays(30))));
	}

	[Fact]
	public async Task FinalizarDesignacionAsync_finaliza_la_situacion_de_revista_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var situacionID = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddYears(-1), null);

		await _servicio.FinalizarDesignacionAsync(new FinalizarDesignacionRequest(catedra.Id, situacionID));

		var situacion = catedra.SituacionesRevista.Single(x => x.Id.Equals(situacionID));
		situacion.Estado.ToString().ShouldBe("Finalizado");
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task FinalizarDesignacionAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.FinalizarDesignacionAsync(
			new FinalizarDesignacionRequest(Guid.NewGuid(), Guid.NewGuid())));
	}
	#endregion

	#region AgregarHorarioAsync / QuitarHorarioAsync
	[Fact]
	public async Task AgregarHorarioAsync_agrega_el_horario_a_la_catedra_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		await _servicio.AgregarHorarioAsync(new AgregarHorarioRequest(catedra.Id, "Mañana", "Lunes", new TimeOnly(8, 0), 40));

		catedra.Horarios.ShouldHaveSingleItem();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task AgregarHorarioAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.AgregarHorarioAsync(
			new AgregarHorarioRequest(Guid.NewGuid(), "Mañana", "Lunes", new TimeOnly(8, 0), 40)));
	}

	[Fact]
	public async Task AgregarHorarioAsync_con_un_turno_invalido_propaga_TurnoInexistenteException()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		await Should.ThrowAsync<TurnoInexistenteException>(() => _servicio.AgregarHorarioAsync(
			new AgregarHorarioRequest(catedra.Id, "Madrugada", "Lunes", new TimeOnly(8, 0), 40)));
	}

	[Fact]
	public async Task AgregarHorarioAsync_superpuesto_con_otra_catedra_de_la_misma_division_lanza_ColisionHorariaEnDivisionException()
	{
		var divisionID = Guid.NewGuid();
		var catedraExistente = SembrarCatedra(Guid.NewGuid(), divisionID);
		catedraExistente.AgregarHorario(new HorarioBuilder().Build());

		var catedraNueva = SembrarCatedra(Guid.NewGuid(), divisionID);

		await Should.ThrowAsync<ColisionHorariaEnDivisionException>(() => _servicio.AgregarHorarioAsync(
			new AgregarHorarioRequest(catedraNueva.Id, "Mañana", "Lunes", new TimeOnly(8, 0), 40)));
	}

	[Fact]
	public async Task AgregarHorarioAsync_con_el_docente_en_funciones_ocupado_en_otra_catedra_lanza_DocenteEnDosAulasException()
	{
		var docente = SembrarDocente();

		var catedraExistente = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var situacionID = catedraExistente.Designar(docente.Id, Cargo.Titular, DateTime.Today.AddYears(-1), null);
		catedraExistente.PonerEnFunciones(situacionID);
		catedraExistente.AgregarHorario(new HorarioBuilder().Build());

		var catedraNueva = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var otraSituacionID = catedraNueva.Designar(docente.Id, Cargo.Titular, DateTime.Today.AddYears(-1), null);
		catedraNueva.PonerEnFunciones(otraSituacionID);

		await Should.ThrowAsync<DocenteEnDosAulasException>(() => _servicio.AgregarHorarioAsync(
			new AgregarHorarioRequest(catedraNueva.Id, "Mañana", "Lunes", new TimeOnly(8, 0), 40)));
	}

	[Fact]
	public async Task QuitarHorarioAsync_quita_el_horario_de_la_catedra_y_guarda()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		catedra.AgregarHorario(new HorarioBuilder().Build());

		await _servicio.QuitarHorarioAsync(new QuitarHorarioRequest(catedra.Id, "Mañana", "Lunes", new TimeOnly(8, 0), 40));

		catedra.Horarios.ShouldBeEmpty();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task QuitarHorarioAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.QuitarHorarioAsync(
			new QuitarHorarioRequest(Guid.NewGuid(), "Mañana", "Lunes", new TimeOnly(8, 0), 40)));
	}

	[Fact]
	public async Task QuitarHorarioAsync_de_un_horario_no_asignado_lanza_HorarioNoAsignadoException()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		var ex = await Should.ThrowAsync<Exception>(() => _servicio.QuitarHorarioAsync(
			new QuitarHorarioRequest(catedra.Id, "Mañana", "Lunes", new TimeOnly(8, 0), 40)));

		ex.GetType().Name.ShouldBe("HorarioNoAsignadoException");
	}
	#endregion

	#region Listar cátedras
	/// <summary>
	/// DDD-13: los nombres de lo que la cátedra referencia por identificador los resuelve Core; la
	/// pantalla los cruzaba en memoria con otros listados.
	/// </summary>
	[Fact]
	public async Task ListarCatedrasSegunMateriaAsync_trae_los_nombres_de_materia_division_y_docente_en_funciones()
	{
		var materia = SembrarMateria(Guid.NewGuid());
		var division = SembrarDivision();
		var docente = SembrarDocente();
		var catedra = SembrarCatedra(materia.Id, division.Id);
		var designacion = catedra.Designar(docente.Id, Cargo.Titular, DateTime.Today.AddYears(-1), null);
		catedra.PonerEnFunciones(designacion);
		var sinNadie = SembrarCatedra(materia.Id, SembrarDivision().Id);

		var catedras = await _servicio.ListarCatedrasSegunMateriaAsync(new ListarCatedrasSegunMateriaRequest(materia.Id));

		var conDocente = catedras.Single(x => x.CatedraID.Equals(catedra.Id));
		conDocente.Materia.ShouldBe(materia.Descripcion);
		conDocente.Division.ShouldBe(division.Descripcion);
		conDocente.DocenteEnFunciones.ShouldBe(docente.DatosPersonales.NombreCompleto());
		catedras.Single(x => x.CatedraID.Equals(sinNadie.Id)).DocenteEnFunciones.ShouldBeNull();
	}

	[Fact]
	public async Task ListarCatedrasSegunMateriaAsync_devuelve_las_catedras_de_la_materia()
	{
		var materiaID = Guid.NewGuid();
		SembrarCatedra(materiaID, Guid.NewGuid());
		SembrarCatedra(materiaID, Guid.NewGuid());
		SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		var catedras = await _servicio.ListarCatedrasSegunMateriaAsync(new ListarCatedrasSegunMateriaRequest(materiaID));

		catedras.Count.ShouldBe(2);
		catedras.ShouldAllBe(x => x.MateriaID.Equals(materiaID));
	}

	[Fact]
	public async Task ListarCatedrasSegunDivisionAsync_devuelve_las_catedras_de_la_division()
	{
		var divisionID = Guid.NewGuid();
		SembrarCatedra(Guid.NewGuid(), divisionID);
		SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		var catedras = await _servicio.ListarCatedrasSegunDivisionAsync(new ListarCatedrasSegunDivisionRequest(divisionID));

		var catedra = catedras.ShouldHaveSingleItem();
		catedra.DivisionID.ShouldBe(divisionID);
	}

	[Fact]
	public async Task ListarCatedrasSegunDocenteAsync_devuelve_las_catedras_designadas_al_docente()
	{
		var docente = SembrarDocente();
		var catedraConDocente = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		catedraConDocente.Designar(docente.Id, Cargo.Titular, DateTime.Today, null);
		SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());

		var catedras = await _servicio.ListarCatedrasSegunDocenteAsync(new ListarCatedrasSegunDocenteRequest(docente.Id));

		var catedra = catedras.ShouldHaveSingleItem();
		catedra.CatedraID.ShouldBe(catedraConDocente.Id);
	}
	#endregion

	#region ListarSituacionesRevistaAsync / ListarHorariosSegunCatedraAsync
	/// <summary>
	/// El historial nombra también a quien ya no trabaja en la escuela: el listado de activos con el
	/// que la pantalla cruzaba los nombres no traía a los docentes dados de baja.
	/// </summary>
	[Fact]
	public async Task ListarSituacionesRevistaAsync_trae_los_nombres_incluso_de_un_docente_dado_de_baja()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var ausente = SembrarDocente();
		var suplente = SembrarDocente();
		var titular = catedra.Designar(ausente.Id, Cargo.Titular, DateTime.Today.AddYears(-1), null);
		var suplencia = catedra.Designar(suplente.Id, Cargo.Suplente, DateTime.Today.AddDays(-5), DateTime.Today.AddMonths(1), titular);
		ausente.Desafectar();

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		var designacionSuplente = situaciones.Single(x => x.SituacionRevistaID.Equals(suplencia));
		designacionSuplente.Docente.ShouldBe(suplente.DatosPersonales.NombreCompleto());
		designacionSuplente.ReemplazaADocente.ShouldBe(ausente.DatosPersonales.NombreCompleto());
		situaciones.Single(x => x.SituacionRevistaID.Equals(titular)).Docente.ShouldBe(ausente.DatosPersonales.NombreCompleto());
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_nombra_Docente_sin_legajo_a_un_docente_inexistente()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddYears(-1), null);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		situaciones.Single().Docente.ShouldBe("Docente sin legajo");
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_devuelve_las_situaciones_marcando_la_que_esta_en_funciones()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var docente = SembrarDocente();
		var situacionID = catedra.Designar(docente.Id, Cargo.Titular, DateTime.Today, null);
		catedra.PonerEnFunciones(situacionID);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		var situacion = situaciones.ShouldHaveSingleItem();
		situacion.SituacionRevistaID.ShouldBe(situacionID);
		situacion.DocenteID.ShouldBe(docente.Id);
		situacion.EnFunciones.ShouldBeTrue();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_ordena_de_la_designacion_mas_reciente_a_la_mas_vieja()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		// Las dos cerradas van como interinas: el cargo a término es el que lleva fecha de fin.
		var vieja = catedra.Designar(Guid.NewGuid(), Cargo.Interino, DateTime.Today.AddYears(-3), DateTime.Today.AddYears(-2));
		var intermedia = catedra.Designar(Guid.NewGuid(), Cargo.Interino, DateTime.Today.AddYears(-2), DateTime.Today.AddYears(-1));
		var reciente = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddMonths(-1), null);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		situaciones.Select(x => x.SituacionRevistaID).ShouldBe(new[] { reciente, intermedia, vieja });
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_marca_no_vigente_una_designacion_aceptada_con_el_periodo_terminado()
	{
		// Vigente sale de SituacionRevista.EsCargoVigente() y no de comparar Estado con "Finalizado":
		// una designación aceptada cuyo período ya terminó también está vencida.
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		catedra.Designar(Guid.NewGuid(), Cargo.Interino, DateTime.Today.AddYears(-2), DateTime.Today.AddYears(-1));

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		var situacion = situaciones.ShouldHaveSingleItem();
		situacion.Estado.ShouldBe("Aceptado");
		situacion.Vigente.ShouldBeFalse();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_marca_vigente_una_designacion_con_el_periodo_en_curso()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		catedra.Designar(Guid.NewGuid(), Cargo.Interino, DateTime.Today.AddMonths(-1), DateTime.Today.AddMonths(6));

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		situaciones.ShouldHaveSingleItem().Vigente.ShouldBeTrue();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_marca_ocupantes_al_titular_y_al_interino_pero_no_al_suplente()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		// El interino va con el período ya terminado: dos ocupantes vigentes no pueden convivir.
		catedra.Designar(Guid.NewGuid(), Cargo.Interino, DateTime.Today.AddYears(-3), DateTime.Today.AddYears(-2));
		var titular = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddYears(-1), null);
		catedra.Designar(Guid.NewGuid(), Cargo.Suplente, DateTime.Today.AddDays(-5), DateTime.Today.AddMonths(1), titular);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		situaciones.Single(x => x.Cargo.Equals("Titular")).EsOcupante.ShouldBeTrue();
		situaciones.Single(x => x.Cargo.Equals("Interino")).EsOcupante.ShouldBeTrue();
		situaciones.Single(x => x.Cargo.Equals("Suplente")).EsOcupante.ShouldBeFalse();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_resuelve_el_docente_reemplazado_por_el_suplente()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var ausenteID = Guid.NewGuid();
		var titular = catedra.Designar(ausenteID, Cargo.Titular, DateTime.Today.AddYears(-1), null);
		var suplencia = catedra.Designar(Guid.NewGuid(), Cargo.Suplente, DateTime.Today.AddDays(-5), DateTime.Today.AddMonths(1), titular);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		// ReemplazaA es el id de la DESIGNACIÓN; ReemplazaADocenteID hace el salto al docente.
		var designacionSuplente = situaciones.Single(x => x.SituacionRevistaID.Equals(suplencia));
		designacionSuplente.ReemplazaA.ShouldBe(titular);
		designacionSuplente.ReemplazaADocenteID.ShouldBe(ausenteID);

		var designacionTitular = situaciones.Single(x => x.SituacionRevistaID.Equals(titular));
		designacionTitular.ReemplazaA.ShouldBeNull();
		designacionTitular.ReemplazaADocenteID.ShouldBeNull();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_marca_la_designacion_que_ya_tiene_un_suplente_vigente()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var titular = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddYears(-1), null);
		var suplencia = catedra.Designar(Guid.NewGuid(), Cargo.Suplente, DateTime.Today.AddDays(-5), DateTime.Today.AddMonths(1), titular);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		situaciones.Single(x => x.SituacionRevistaID.Equals(titular)).TieneSuplenteVigente.ShouldBeTrue();
		situaciones.Single(x => x.SituacionRevistaID.Equals(suplencia)).TieneSuplenteVigente.ShouldBeFalse();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_no_marca_suplente_vigente_cuando_la_suplencia_ya_termino()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		var titular = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today.AddYears(-2), null);
		catedra.Designar(Guid.NewGuid(), Cargo.Suplente, DateTime.Today.AddMonths(-6), DateTime.Today.AddMonths(-3), titular);

		var situaciones = await _servicio.ListarSituacionesRevistaAsync(new ListarSituacionesRevistaRequest(catedra.Id));

		situaciones.Single(x => x.SituacionRevistaID.Equals(titular)).TieneSuplenteVigente.ShouldBeFalse();
	}

	[Fact]
	public async Task ListarSituacionesRevistaAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.ListarSituacionesRevistaAsync(
			new ListarSituacionesRevistaRequest(Guid.NewGuid())));
	}

	[Fact]
	public async Task ListarHorariosSegunCatedraAsync_devuelve_los_horarios_de_la_catedra()
	{
		var catedra = SembrarCatedra(Guid.NewGuid(), Guid.NewGuid());
		catedra.AgregarHorario(new HorarioBuilder().Build());

		var horarios = await _servicio.ListarHorariosSegunCatedraAsync(new ListarHorariosRequest(catedra.Id));

		horarios.ShouldHaveSingleItem();
	}

	[Fact]
	public async Task ListarHorariosSegunCatedraAsync_con_una_catedra_inexistente_lanza_CatedraNoEncontradaException()
	{
		await Should.ThrowAsync<CatedraNoEncontradaException>(() => _servicio.ListarHorariosSegunCatedraAsync(
			new ListarHorariosRequest(Guid.NewGuid())));
	}
	#endregion
}
