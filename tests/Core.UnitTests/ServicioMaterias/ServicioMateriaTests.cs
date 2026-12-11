using Core.ServicioMaterias;
using Core.ServicioMaterias.DTOs.Requests;
using Core.ServicioMaterias.DTOs.Responses;
using Core.ServicioCurriculas.Exceptions;
using Core.ServicioMaterias.Exceptions;
using Core.UnitTests.Infraestructura;
using Domain.Catedras;
using Domain.Catedras.SituacionesRevista;
using Domain.Cursantes.Calificaciones;
using Domain.Curriculas;
using Domain.Curriculas.Exceptions;
using Domain.Materias;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioMaterias;

/// <summary>
/// <see cref="IServicioMateria"/>: los 4 casos de uso (listar, registrar, modificar, eliminar)
/// con camino feliz y de error, más una prueba por cada excepción propia de <c>Core</c>
/// (<see cref="NombreMateriaDuplicadoException"/>, <see cref="LimiteEspaciosCurricularesException"/>,
/// <see cref="LimiteHorasSemanalesException"/>): ninguna de esas tres reglas vive en el agregado.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class ServicioMateriaTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioMateria _servicio;

	public ServicioMateriaTests()
	{
		_servicio = _host.Resolver<IServicioMateria>();
	}

	private Curricula SembrarCurriculaVigente(Guid? cursoID = null)
	{
		var curricula = new CurriculaBuilder().ConCurso(cursoID ?? Guid.NewGuid()).Build();
		_host.UnidadDeTrabajo.CurriculasFake.Sembrar(curricula);
		return curricula;
	}

	private Materia SembrarMateria(Guid curriculaID, string descripcion = "Matemática", int horasCatedra = 4)
	{
		var materia = new MateriaBuilder()
			.ConCurricula(curriculaID)
			.ConDescripcion(descripcion)
			.ConHorasCatedra(horasCatedra)
			.Build();
		_host.UnidadDeTrabajo.MateriasFake.Sembrar(materia);
		return materia;
	}

	private Catedra SembrarCatedra(Guid materiaID)
	{
		var catedra = new CatedraBuilder().ConMateria(materiaID).ConDivision(Guid.NewGuid()).Build();
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(catedra);
		return catedra;
	}

	private void SembrarCalificacion(Guid materiaID)
	{
		var cursante = new CursanteBuilder().Build();
		cursante.RegistrarCalificacion(materiaID, DateTime.Today, Periodo.PrimerCuatrimestre, false, 8, null);
		_host.UnidadDeTrabajo.CursantesFake.Sembrar(cursante);
	}

	private Curricula SembrarCurriculaDesafectada(Guid? cursoID = null)
	{
		var curricula = new CurriculaBuilder()
			.ConCurso(cursoID ?? Guid.NewGuid())
			.ConFechaInicio(DateTime.Today.AddYears(-1))
			.ConFechaFin(DateTime.Today.AddDays(-1))
			.Build();
		_host.UnidadDeTrabajo.CurriculasFake.Sembrar(curricula);
		return curricula;
	}

	#region Vigencia de la currícula
	// Una currícula desafectada es el registro histórico de un diseño que ya no rige: se puede
	// consultar, pero no editar. Antes no se verificaba y las tres mutaciones la aceptaban.
	[Fact]
	public async Task RegistrarMateriaAsync_en_una_curricula_desafectada_lanza_CurriculaNoVigenteException()
	{
		var curricula = SembrarCurriculaDesafectada();

		await Should.ThrowAsync<CurriculaNoVigenteException>(() => _servicio.RegistrarMateriaAsync(
			new RegistrarMateriaRequest(curricula.CursoID, curricula.Id, "Matemática", 4)));
	}

	[Fact]
	public async Task ModificarMateriaAsync_en_una_curricula_desafectada_lanza_CurriculaNoVigenteException()
	{
		var curricula = SembrarCurriculaDesafectada();
		var materia = SembrarMateria(curricula.Id);

		await Should.ThrowAsync<CurriculaNoVigenteException>(() => _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id, "Lengua", 6)));
	}

	[Fact]
	public async Task EliminarMateriaAsync_en_una_curricula_desafectada_lanza_CurriculaNoVigenteException()
	{
		var curricula = SembrarCurriculaDesafectada();
		var materia = SembrarMateria(curricula.Id);

		await Should.ThrowAsync<CurriculaNoVigenteException>(() => _servicio.EliminarMateriaAsync(
			new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id)));
	}

	[Fact]
	public async Task ListarMateriasSegunCurriculaAsync_en_una_curricula_desafectada_devuelve_el_historico()
	{
		var curricula = SembrarCurriculaDesafectada();
		SembrarMateria(curricula.Id);

		var materias = await _servicio.ListarMateriasSegunCurriculaAsync(
			new ListarMateriasSegunCurriculaRequest(curricula.CursoID, curricula.Id));

		materias.Count.ShouldBe(1);
	}
	#endregion

	#region ListarMateriasSegunCurriculaAsync
	[Fact]
	public async Task ListarMateriasSegunCurriculaAsync_lista_las_materias_de_la_curricula()
	{
		var curricula = SembrarCurriculaVigente();
		SembrarMateria(curricula.Id, "Matemática");
		SembrarMateria(curricula.Id, "Lengua");
		SembrarMateria(Guid.NewGuid(), "De otra currícula");

		var materias = await _servicio.ListarMateriasSegunCurriculaAsync(
			new ListarMateriasSegunCurriculaRequest(curricula.CursoID, curricula.Id));

		materias.Count.ShouldBe(2);
		materias.ShouldAllBe(x => x.CurriculaID == curricula.Id);
	}

	[Fact]
	public async Task ListarMateriasSegunCurriculaAsync_con_una_curricula_inexistente_lanza_CurriculaNoEncontradaException()
	{
		await Should.ThrowAsync<CurriculaNoEncontradaException>(() => _servicio.ListarMateriasSegunCurriculaAsync(
			new ListarMateriasSegunCurriculaRequest(Guid.NewGuid(), Guid.NewGuid())));
	}
	#endregion

	#region RegistrarMateriaAsync
	[Fact]
	public async Task RegistrarMateriaAsync_agrega_la_materia_a_la_curricula_y_guarda()
	{
		var curricula = SembrarCurriculaVigente();

		var materiaID = await _servicio.RegistrarMateriaAsync(
			new RegistrarMateriaRequest(curricula.CursoID, curricula.Id, "Matemática", 4));

		var materia = _host.UnidadDeTrabajo.MateriasFake.Elementos.ShouldHaveSingleItem();
		materia.Id.ShouldBe(materiaID);
		materia.CurriculaID.ShouldBe(curricula.Id);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task RegistrarMateriaAsync_con_una_curricula_inexistente_lanza_CurriculaNoEncontradaException()
	{
		await Should.ThrowAsync<CurriculaNoEncontradaException>(() => _servicio.RegistrarMateriaAsync(
			new RegistrarMateriaRequest(Guid.NewGuid(), Guid.NewGuid(), "Matemática", 4)));
	}

	[Fact]
	public async Task RegistrarMateriaAsync_con_nombre_duplicado_lanza_NombreMateriaDuplicadoException()
	{
		var curricula = SembrarCurriculaVigente();
		SembrarMateria(curricula.Id, "Matemática");

		await Should.ThrowAsync<NombreMateriaDuplicadoException>(() => _servicio.RegistrarMateriaAsync(
			new RegistrarMateriaRequest(curricula.CursoID, curricula.Id, "Matemática", 4)));
	}

	[Fact]
	public async Task RegistrarMateriaAsync_al_superar_el_limite_de_espacios_curriculares_lanza_LimiteEspaciosCurricularesException()
	{
		var curricula = SembrarCurriculaVigente();
		for (var i = 0; i < 14; i++)
		{
			SembrarMateria(curricula.Id, $"Materia {i}", horasCatedra: 1);
		}

		await Should.ThrowAsync<LimiteEspaciosCurricularesException>(() => _servicio.RegistrarMateriaAsync(
			new RegistrarMateriaRequest(curricula.CursoID, curricula.Id, "Materia extra", 1)));
	}

	[Fact]
	public async Task RegistrarMateriaAsync_al_superar_el_limite_de_horas_catedra_semanales_lanza_LimiteHorasSemanalesException()
	{
		var curricula = SembrarCurriculaVigente();
		SembrarMateria(curricula.Id, "Matemática", 40);

		await Should.ThrowAsync<LimiteHorasSemanalesException>(() => _servicio.RegistrarMateriaAsync(
			new RegistrarMateriaRequest(curricula.CursoID, curricula.Id, "Física", 1)));
	}
	#endregion

	#region ModificarMateriaAsync
	[Fact]
	public async Task ModificarMateriaAsync_actualiza_descripcion_y_horas_de_la_materia()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id, "Matemática", 4);

		await _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id, "Matemática II", 6));

		materia.Descripcion.ShouldBe("Matemática II");
		materia.HorasCatedra.ShouldBe(6);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task ModificarMateriaAsync_con_una_curricula_inexistente_lanza_CurriculaNoEncontradaException()
	{
		await Should.ThrowAsync<CurriculaNoEncontradaException>(() => _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Matemática", 4)));
	}

	[Fact]
	public async Task ModificarMateriaAsync_no_cuenta_las_horas_actuales_de_la_misma_materia_contra_el_limite()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id, "Matemática", 10);
		SembrarMateria(curricula.Id, "Lengua", 30);

		// Total actual: 40 (límite). Si el servicio no excluyera la propia materia del cálculo,
		// esto lanzaría LimiteHorasSemanalesException aunque el valor final no cambie.
		await _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id, "Matemática", 10));

		materia.HorasCatedra.ShouldBe(10);
	}

	// Una cátedra guarda una copia de las horas de su materia al crearse. Si la materia
	// cambia después, esa copia queda desalineada sin que nada lo detecte, así que mientras haya
	// cátedras la carga horaria no se puede tocar.
	[Fact]
	public async Task ModificarMateriaAsync_cambiando_las_horas_con_catedras_registradas_lanza_MateriaConCatedrasException()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id, "Matemática", 4);
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(new CatedraBuilder().ConMateria(materia.Id).ConCargaHoraria(4).Build());

		await Should.ThrowAsync<MateriaConCatedrasException>(() => _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id, "Matemática", 6)));

		materia.HorasCatedra.ShouldBe(4);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(0);
	}

	[Fact]
	public async Task ModificarMateriaAsync_sin_cambiar_las_horas_permite_corregir_la_descripcion_aun_con_catedras()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id, "Matematica", 4);
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(new CatedraBuilder().ConMateria(materia.Id).ConCargaHoraria(4).Build());

		await _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id, "Matemática", 4));

		materia.Descripcion.ShouldBe("Matemática");
		materia.HorasCatedra.ShouldBe(4);
	}

	[Fact]
	public async Task ModificarMateriaAsync_cambiando_las_horas_de_una_materia_sin_catedras_lo_permite()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id, "Matemática", 4);
		// Una cátedra de OTRA materia no debe bloquear: la regla es por materia, no global.
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(new CatedraBuilder().ConCargaHoraria(4).Build());

		await _servicio.ModificarMateriaAsync(
			new ModificarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id, "Matemática", 6));

		materia.HorasCatedra.ShouldBe(6);
	}
	#endregion

	#region EliminarMateriaAsync
	[Fact]
	public async Task EliminarMateriaAsync_quita_la_materia_de_la_curricula()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);

		await _servicio.EliminarMateriaAsync(new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id));

		_host.UnidadDeTrabajo.MateriasFake.Elementos.ShouldBeEmpty();

		// Dos guardados, no uno: el primero despacha MateriaEliminadaEvent para que las cátedras
		// huérfanas se limpien con la materia todavía viva, y recién el segundo la borra. Invertir
		// ese orden rompe contra SQL Server con "the association ... has been severed".
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(2);
	}

	[Fact]
	public async Task EliminarMateriaAsync_con_una_curricula_inexistente_lanza_CurriculaNoEncontradaException()
	{
		await Should.ThrowAsync<CurriculaNoEncontradaException>(() => _servicio.EliminarMateriaAsync(
			new EliminarMateriaRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())));
	}

	// Antes el borrado limpiaba las cátedras y recién después fallaba por FK_CALIFICACION_MATERIA
	// (Restrict): la materia quedaba en pie y sin cátedras. La guarda rechaza sin guardar nada.
	[Fact]
	public async Task EliminarMateriaAsync_con_calificaciones_lanza_MateriaConCalificacionesException_sin_guardar()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);
		SembrarCalificacion(materia.Id);

		await Should.ThrowAsync<MateriaConCalificacionesException>(() => _servicio.EliminarMateriaAsync(
			new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id)));

		_host.UnidadDeTrabajo.MateriasFake.Elementos.ShouldHaveSingleItem();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(0);
	}

	[Fact]
	public async Task EliminarMateriaAsync_con_un_docente_designado_lanza_MateriaConDocentesDesignadosException_sin_guardar()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);
		var catedra = SembrarCatedra(materia.Id);
		catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today, null);

		await Should.ThrowAsync<MateriaConDocentesDesignadosException>(() => _servicio.EliminarMateriaAsync(
			new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id)));

		_host.UnidadDeTrabajo.CatedrasFake.Elementos.ShouldHaveSingleItem();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(0);
	}

	// FK_SITUACION_REVISTA_CATEDRA está en cascada: una designación finalizada también es historia de
	// servicio del docente que el borrado se llevaría puesta.
	[Fact]
	public async Task EliminarMateriaAsync_con_una_designacion_finalizada_tambien_se_rechaza()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);
		var catedra = SembrarCatedra(materia.Id);
		var designacion = catedra.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today, null);
		catedra.FinalizarDesignacion(designacion);

		await Should.ThrowAsync<MateriaConDocentesDesignadosException>(() => _servicio.EliminarMateriaAsync(
			new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id)));
	}

	[Fact]
	public async Task EliminarMateriaAsync_con_catedras_sin_docente_quita_la_materia()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);
		SembrarCatedra(materia.Id);

		await _servicio.EliminarMateriaAsync(new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id));

		_host.UnidadDeTrabajo.MateriasFake.Elementos.ShouldBeEmpty();
	}
	#endregion

	#region ConsultarImpactoEliminacionMateriaAsync
	[Fact]
	public async Task ConsultarImpactoEliminacionMateriaAsync_informa_catedras_designaciones_y_calificaciones()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);
		SembrarCatedra(materia.Id);
		var conDocente = SembrarCatedra(materia.Id);
		conDocente.Designar(Guid.NewGuid(), Cargo.Titular, DateTime.Today, null);
		SembrarCalificacion(materia.Id);
		// Una nota de otra materia no cuenta: la regla es por materia.
		SembrarCalificacion(Guid.NewGuid());

		var impacto = await _servicio.ConsultarImpactoEliminacionMateriaAsync(
			new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id));

		impacto.Catedras.ShouldBe(2);
		impacto.Designaciones.ShouldBe(1);
		impacto.Calificaciones.ShouldBe(1);
		impacto.EstaBloqueada.ShouldBeTrue();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(0);
	}

	[Fact]
	public async Task ConsultarImpactoEliminacionMateriaAsync_de_una_materia_sin_uso_no_esta_bloqueada()
	{
		var curricula = SembrarCurriculaVigente();
		var materia = SembrarMateria(curricula.Id);

		var impacto = await _servicio.ConsultarImpactoEliminacionMateriaAsync(
			new EliminarMateriaRequest(curricula.CursoID, curricula.Id, materia.Id));

		impacto.ShouldBe(new ImpactoEliminacionMateriaResponse(Catedras: 0, Designaciones: 0, Calificaciones: 0));
		impacto.EstaBloqueada.ShouldBeFalse();
	}
	#endregion
}
