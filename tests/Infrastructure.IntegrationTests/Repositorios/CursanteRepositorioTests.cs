using Domain.Cursantes;
using Domain.Cursantes.Calificaciones;
using EDUSIS.TestSupport.Builders;
using EDUSIS.TestSupport.Infraestructura;
using Infrastructure.IntegrationTests.Infraestructura;
using Shouldly;
using Xunit;

namespace Infrastructure.IntegrationTests.Repositorios;

public sealed class CursanteRepositorioTests : BaseIntegracion
{
	public CursanteRepositorioTests(SqlServerFixture fixture)
		: base(fixture)
	{
	}

	[RequiereSqlServerFact]
	public async Task ExisteInscripcionActivaAsync_es_true_cuando_hay_inscripcion_activa_del_alumno_en_el_ciclo()
	{
		var alumnoID = await SembrarAlumnoAsync();
		var divisionID = await SembrarDivisionAsync(await SembrarCursoAsync());
		var ciclo = CicloLectivo.Crear("2024");
		var cursante = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionID)
			.ConCicloLectivo(ciclo)
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.Add(cursante);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		(await uow.Cursantes.ExisteInscripcionActivaAsync(alumnoID, ciclo)).ShouldBeTrue();
		var otroCiclo = CicloLectivo.Crear("2025");
		(await uow.Cursantes.ExisteInscripcionActivaAsync(alumnoID, otroCiclo)).ShouldBeFalse();
	}

	[RequiereSqlServerFact]
	public async Task ExisteInscripcionActivaAsync_es_false_cuando_la_inscripcion_del_ciclo_esta_cerrada()
	{
		// Consecuencia 2 del traslado: con la inscripción de origen cerrada, la guarda de
		// inscripción duplicada tiene que dejar pasar la inscripción en la división destino.
		var alumnoID = await SembrarAlumnoAsync();
		var divisionID = await SembrarDivisionAsync(await SembrarCursoAsync());
		var ciclo = CicloLectivo.Crear("2024");
		var cursante = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionID)
			.ConCicloLectivo(ciclo)
			.ConFechaInicio(DateTime.Today.AddDays(-30))
			.DadoDeBajaEl(DateTime.Today.AddDays(-1))
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.Add(cursante);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		(await uow.Cursantes.ExisteInscripcionActivaAsync(alumnoID, ciclo)).ShouldBeFalse();
	}

	[RequiereSqlServerFact]
	public async Task BuscarInscripcionesDelCicloAsync_trae_las_activas_y_las_cerradas_del_ciclo()
	{
		var cursoID = await SembrarCursoAsync();
		var divisionAID = await SembrarDivisionAsync(cursoID, "A");
		var divisionBID = await SembrarDivisionAsync(cursoID, "B");
		var alumnoID = await SembrarAlumnoAsync();
		var ciclo = CicloLectivo.Crear("2024");

		var cerrada = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionAID)
			.ConCicloLectivo(ciclo)
			.ConFechaInicio(DateTime.Today.AddDays(-30))
			.DadoDeBajaEl(DateTime.Today.AddDays(-10))
			.Build();
		var activa = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionBID)
			.ConCicloLectivo(ciclo)
			.ConFechaInicio(DateTime.Today.AddDays(-10))
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(cerrada, activa);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var inscripciones = await uow.Cursantes.BuscarInscripcionesDelCicloAsync(alumnoID, ciclo);
		inscripciones.Count.ShouldBe(2);
		inscripciones.Select(x => x.Id).ShouldBe(new[] { cerrada.Id, activa.Id });
	}

	[RequiereSqlServerFact]
	public async Task BuscarInscripcionesDelAlumnoAsync_trae_el_historial_completo_ordenado_por_fecha_de_inicio()
	{
		var cursoID = await SembrarCursoAsync();
		var divisionID = await SembrarDivisionAsync(cursoID);
		var alumnoID = await SembrarAlumnoAsync();

		var anterior = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2024"))
			.ConFechaInicio(new DateTime(2024, 3, 1))
			.DadoDeBajaEl(new DateTime(2024, 12, 1))
			.Build();
		var vigente = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2025"))
			.ConFechaInicio(new DateTime(2025, 3, 1))
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(vigente, anterior);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var historial = await uow.Cursantes.BuscarInscripcionesDelAlumnoAsync(alumnoID);
		historial.Select(x => x.Id).ShouldBe(new[] { anterior.Id, vigente.Id });
	}

	[RequiereSqlServerFact]
	public async Task ContarCursantesDeDivisionAsync_devuelve_cantidad_de_cursantes_activos()
	{
		var cursoID = await SembrarCursoAsync();
		var divisionID = await SembrarDivisionAsync(cursoID);
		var ciclo = CicloLectivo.Crear("2024");
		var alumno1ID = await SembrarAlumnoAsync();
		var alumno2ID = await SembrarAlumnoAsync();

		var cursante1 = new CursanteBuilder()
			.ConAlumno(alumno1ID)
			.ConDivision(divisionID)
			.ConCicloLectivo(ciclo)
			.Build();
		var cursante2 = new CursanteBuilder()
			.ConAlumno(alumno2ID)
			.ConDivision(divisionID)
			.ConCicloLectivo(ciclo)
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(cursante1, cursante2);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var cuenta = await uow.Cursantes.ContarCursantesDeDivisionAsync(divisionID, ciclo);
		cuenta.ShouldBe(2);
	}

	[RequiereSqlServerFact]
	public async Task BuscarInscripcionActivaAsync_devuelve_la_inscripcion_activa_del_alumno()
	{
		var alumnoID = await SembrarAlumnoAsync();
		var divisionID = await SembrarDivisionAsync(await SembrarCursoAsync());
		var ciclo = CicloLectivo.Crear("2024");
		var cursante = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionID)
			.ConCicloLectivo(ciclo)
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.Add(cursante);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var encontrada = await uow.Cursantes.BuscarInscripcionActivaAsync(alumnoID, ciclo);
		encontrada.ShouldNotBeNull();
		encontrada.Id.ShouldBe(cursante.Id);
	}

	[RequiereSqlServerFact]
	public async Task BuscarInscripcionActivaAsync_no_devuelve_si_no_existe()
	{
		var alumnoID = await SembrarAlumnoAsync();
		var divisionID = await SembrarDivisionAsync(await SembrarCursoAsync());
		var ciclo = CicloLectivo.Crear("2024");

		using var uow = CrearUnidadDeTrabajo();

		var encontrada = await uow.Cursantes.BuscarInscripcionActivaAsync(alumnoID, ciclo);
		encontrada.ShouldBeNull();
	}

	[RequiereSqlServerFact]
	public async Task BuscarPorDivisionAsync_devuelve_todos_los_cursantes_de_la_division_en_el_ciclo()
	{
		var cursoID = await SembrarCursoAsync();
		var division1ID = await SembrarDivisionAsync(cursoID, "A");
		var division2ID = await SembrarDivisionAsync(cursoID, "B");
		var ciclo = CicloLectivo.Crear("2024");
		var alumno1ID = await SembrarAlumnoAsync();
		var alumno2ID = await SembrarAlumnoAsync();
		var alumno3ID = await SembrarAlumnoAsync();

		var cursante1 = new CursanteBuilder().ConAlumno(alumno1ID).ConDivision(division1ID).ConCicloLectivo(ciclo).Build();
		var cursante2 = new CursanteBuilder().ConAlumno(alumno2ID).ConDivision(division1ID).ConCicloLectivo(ciclo).Build();
		var cursante3 = new CursanteBuilder().ConAlumno(alumno3ID).ConDivision(division2ID).ConCicloLectivo(ciclo).Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(cursante1, cursante2, cursante3);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var cursantesDiv1 = await uow.Cursantes.BuscarPorDivisionAsync(division1ID, ciclo);
		cursantesDiv1.Count.ShouldBe(2);
		cursantesDiv1.ShouldAllBe(x => x.DivisionID == division1ID && x.CicloLectivo.Periodo == ciclo.Periodo);

		var cursantesDiv2 = await uow.Cursantes.BuscarPorDivisionAsync(division2ID, ciclo);
		cursantesDiv2.Count.ShouldBe(1);
	}

	/// <remarks>
	/// Las cuatro inscripciones separan los tres filtros: la activa y la cerrada del ciclo entran; la
	/// del otro ciclo y la de otra división, no. Con las calificaciones cargadas, porque el resumen
	/// de la división promedia sobre ellas.
	/// </remarks>
	[RequiereSqlServerFact]
	public async Task BuscarInscripcionesDeDivisionDelCicloAsync_devuelve_activas_y_cerradas_del_ciclo_con_calificaciones()
	{
		var cursoID = await SembrarCursoAsync();
		var divisionID = await SembrarDivisionAsync(cursoID, "A");
		var otraDivisionID = await SembrarDivisionAsync(cursoID, "B");
		var materiaID = await SembrarMateriaAsync(await SembrarCurriculaAsync(cursoID));
		var ciclo = CicloLectivo.Crear("2024");
		var otroCiclo = CicloLectivo.Crear("2023");

		var activa = new CursanteBuilder().ConAlumno(await SembrarAlumnoAsync()).ConDivision(divisionID).ConCicloLectivo(ciclo).Build();
		activa.RegistrarCalificacion(materiaID, DateTime.Today, Periodo.Final, false, 8, null);
		var cerrada = new CursanteBuilder().ConAlumno(await SembrarAlumnoAsync()).ConDivision(divisionID).ConCicloLectivo(ciclo).DadoDeBajaEl(DateTime.Today).Build();
		var deOtroCiclo = new CursanteBuilder().ConAlumno(await SembrarAlumnoAsync()).ConDivision(divisionID).ConCicloLectivo(otroCiclo).Build();
		var deOtraDivision = new CursanteBuilder().ConAlumno(await SembrarAlumnoAsync()).ConDivision(otraDivisionID).ConCicloLectivo(ciclo).Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(activa, cerrada, deOtroCiclo, deOtraDivision);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var inscripciones = await uow.Cursantes.BuscarInscripcionesDeDivisionDelCicloAsync(divisionID, ciclo);

		inscripciones.Select(x => x.Id).ShouldBe(new[] { activa.Id, cerrada.Id }, ignoreOrder: true);
		inscripciones.Single(x => x.Id == activa.Id).Calificaciones.ShouldHaveSingleItem();
	}

	[RequiereSqlServerFact]
	public async Task BuscarInscriptosEnFechaAsync_devuelve_ids_de_cursantes_dentro_del_rango_de_fechas()
	{
		var cursoID = await SembrarCursoAsync();
		var divisionID = await SembrarDivisionAsync(cursoID);
		var hoy = DateTime.Today;
		var alumno1ID = await SembrarAlumnoAsync();
		var alumno2ID = await SembrarAlumnoAsync();

		var cursante1 = new CursanteBuilder()
			.ConAlumno(alumno1ID)
			.ConDivision(divisionID)
			.ConFechaInicio(hoy.AddDays(-10))
			.Build();
		var cursante2 = new CursanteBuilder()
			.ConAlumno(alumno2ID)
			.ConDivision(divisionID)
			.ConFechaInicio(hoy.AddDays(5))
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(cursante1, cursante2);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var inscritos = await uow.Cursantes.BuscarInscriptosEnFechaAsync(divisionID, hoy);
		// Solo cursante1 está vigente en esa fecha (FechaInicio <= hoy)
		inscritos.Count.ShouldBe(1);
		inscritos.ShouldContain(cursante1.Id);
		inscritos.ShouldNotContain(cursante2.Id);
	}

	/// <summary>
	/// La inscripción de un ciclo terminado queda abierta, así que filtrar sólo por fechas sumaba a la
	/// planilla a los alumnos de años anteriores.
	/// </summary>
	[RequiereSqlServerFact]
	public async Task BuscarInscriptosEnFechaAsync_excluye_a_los_inscriptos_de_ciclos_anteriores()
	{
		var divisionID = await SembrarDivisionAsync(await SembrarCursoAsync());
		var fecha = new DateTime(2026, 5, 11);

		var anterior = new CursanteBuilder()
			.ConAlumno(await SembrarAlumnoAsync())
			.ConDivision(divisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2025"))
			.ConFechaInicio(new DateTime(2025, 3, 1))
			.Build();
		var actual = new CursanteBuilder()
			.ConAlumno(await SembrarAlumnoAsync())
			.ConDivision(divisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2026"))
			.ConFechaInicio(new DateTime(2026, 3, 1))
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(anterior, actual);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var inscriptos = await uow.Cursantes.BuscarInscriptosEnFechaAsync(divisionID, fecha);

		inscriptos.ShouldBe(new[] { actual.Id });
	}

	[RequiereSqlServerFact]
	public async Task BuscarPorIDAsync_carga_las_calificaciones_del_cursante()
	{
		var cursoID = await SembrarCursoAsync();
		var curriculaID = await SembrarCurriculaAsync(cursoID);
		var divisionID = await SembrarDivisionAsync(cursoID);
		var materiaID = await SembrarMateriaAsync(curriculaID);
		var alumnoID = await SembrarAlumnoAsync();
		var ciclo = CicloLectivo.Crear("2024");
		var cursante = new CursanteBuilder()
			.ConAlumno(alumnoID)
			.ConDivision(divisionID)
			.ConCicloLectivo(ciclo)
			.Build();

		// Registrar una calificación real
		cursante.RegistrarCalificacion(materiaID, DateTime.Today, Periodo.PrimerCuatrimestre, false, 8.5, null);

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.Add(cursante);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var cargado = await uow.Cursantes.BuscarPorIDAsync(cursante.Id);
		cargado.ShouldNotBeNull();
		cargado.Calificaciones.Count.ShouldBe(1);
		cargado.Calificaciones.First().MateriaID.ShouldBe(materiaID);
		cargado.Calificaciones.First().Nota.ShouldBe(8.5);
	}

	/// <summary>
	/// El catálogo <c>ciclo_lectivo</c> es la fuente del desplegable de período en las pantallas
	/// de reportes y documentación. Tiene que probarse contra SQL Server y no contra el fake: la
	/// consulta sale de un shared-type entity sobre <c>Dictionary&lt;string, object&gt;</c>, lee la
	/// columna con <c>EF.Property</c> y la columna tiene conversión a <c>smallint</c>. Nada de eso
	/// falla al compilar.
	/// </summary>
	[RequiereSqlServerFact]
	public async Task ListarCiclosLectivosAsync_trae_el_catalogo_del_mas_reciente_al_mas_antiguo()
	{
		using var uow = CrearUnidadDeTrabajo();

		var ciclos = await uow.Cursantes.ListarCiclosLectivosAsync();

		// Los períodos los siembra CicloLectivoConfiguration con HasData, así que no hace falta
		// sembrar nada: el catálogo existe desde la migración.
		ciclos.ShouldNotBeEmpty();
		ciclos.Select(x => x.Periodo).ShouldContain("2026");

		// Orden numérico descendente, no alfabético: es lo que hace que el desplegable abra en los
		// años en curso y no en 2020.
		var periodos = ciclos.Select(x => int.Parse(x.Periodo)).ToList();
		periodos.ShouldBe(periodos.OrderByDescending(x => x).ToList());
	}

	/// <remarks>
	/// <para>
	/// La consume el borrado de la división. Es la hermana en objetos de
	/// <c>ContarInscripcionesDeDivisionAsync</c> y tiene que ver lo mismo que ella:
	/// <strong>todas</strong> las inscripciones, activas y cerradas, de cualquier ciclo. Esta prueba
	/// siembra una cerrada de un ciclo anterior a propósito — es el caso que el filtro por
	/// <c>FechaFin</c> de <c>BuscarPorDivisionAsync</c> dejaría afuera y que haría fallar el DELETE
	/// contra <c>FK_CURSANTE_DIVISION</c>, que es <c>Restrict</c>.
	/// </para>
	/// <para>
	/// Afirma además que las calificaciones vienen cargadas: el <c>Include</c> de <c>Consulta()</c> es
	/// lo que permite contarlas para el diálogo de impacto sin una consulta por cursante.
	/// </para>
	/// </remarks>
	[RequiereSqlServerFact]
	public async Task BuscarInscripcionesDeDivisionAsync_trae_activas_y_cerradas_de_cualquier_ciclo_con_sus_calificaciones()
	{
		var cursoID = await SembrarCursoAsync();
		var divisionID = await SembrarDivisionAsync(cursoID);
		var otraDivisionID = await SembrarDivisionAsync(cursoID, "B");
		var curriculaID = await SembrarCurriculaAsync(cursoID);
		var materiaID = await SembrarMateriaAsync(curriculaID);

		var cerrada = new CursanteBuilder()
			.ConAlumno(await SembrarAlumnoAsync())
			.ConDivision(divisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2024"))
			.ConFechaInicio(new DateTime(2024, 3, 1))
			.DadoDeBajaEl(new DateTime(2024, 12, 1))
			.Build();
		cerrada.RegistrarCalificacion(materiaID, new DateTime(2024, 6, 1), Periodo.PrimerCuatrimestre, false, 7, null);

		var vigente = new CursanteBuilder()
			.ConAlumno(await SembrarAlumnoAsync())
			.ConDivision(divisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2025"))
			.ConFechaInicio(new DateTime(2025, 3, 1))
			.Build();

		var ajena = new CursanteBuilder()
			.ConAlumno(await SembrarAlumnoAsync())
			.ConDivision(otraDivisionID)
			.ConCicloLectivo(CicloLectivo.Crear("2025"))
			.Build();

		await using (var contexto = Fixture.CrearContexto())
		{
			contexto.AddRange(cerrada, vigente, ajena);
			await contexto.SaveChangesAsync();
		}

		using var uow = CrearUnidadDeTrabajo();

		var inscripciones = await uow.Cursantes.BuscarInscripcionesDeDivisionAsync(divisionID);

		inscripciones.Select(x => x.Id).ShouldBe(new[] { cerrada.Id, vigente.Id });
		inscripciones.Sum(x => x.Calificaciones.Count).ShouldBe(1);

		// Coincide con el contador, que es la invariante que las mantiene alineadas: si una filtrara y
		// la otra no, el diálogo informaría una cifra y el borrado fallaría contra la clave ajena.
		(await uow.Cursantes.ContarInscripcionesDeDivisionAsync(divisionID)).ShouldBe(inscripciones.Count);
	}
}
