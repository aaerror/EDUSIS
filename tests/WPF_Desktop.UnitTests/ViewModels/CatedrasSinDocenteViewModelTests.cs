using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Responses;
using NSubstitute;
using Shouldly;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias.SituacionRevista;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// CORE-40 en la UI: el listado de cátedras sin docente en funciones y su salto a Situación de revista.
/// </summary>
[Trait("Categoria", "Unidad")]
public class CatedrasSinDocenteViewModelTests
{
	private static CatedraSinDocenteEnFuncionesResponse Catedra(string? ocupante = null, string? suplente = null) =>
		new(CatedraID: Guid.NewGuid(), MateriaID: Guid.NewGuid(), CursoID: Guid.NewGuid(),
			Grado: "Primero", NivelEducativo: "Secundario", Materia: "Matemática", Division: "1° Año A",
			CargaHoraria: 4, Ocupante: ocupante, Suplente: suplente);

	[Theory]
	[InlineData(null, null, "Designar un docente")]
	[InlineData("Pérez, Ana", null, "Designar un suplente")]
	[InlineData("Pérez, Ana", "Gómez, Luis", "Poner en funciones al suplente")]
	public void QueFalta_sale_del_ocupante_y_el_suplente_vigentes(string? ocupante, string? suplente, string esperado) =>
		new CatedraSinDocenteViewModel(Catedra(ocupante, suplente)).QueFalta.ShouldBe(esperado);

	/// <summary>
	/// Sin el curso, la miga "Diseño curricular" a la que se vuelve desde Cátedras abriría con el
	/// curso de otra pantalla.
	/// </summary>
	[Fact]
	public async Task Abrir_deja_elegidos_curso_materia_y_catedra_y_navega_a_situacion_de_revista()
	{
		var response = Catedra();
		var servicio = Substitute.For<IServicioCatedra>();
		servicio.ListarCatedrasSinDocenteEnFuncionesAsync()
				.Returns(Task.FromResult<IReadOnlyCollection<CatedraSinDocenteEnFuncionesResponse>>(new[] { response }));
		var situacionRevista = new NavegacionFalsa<GestionSituacionRevistaViewModel>();
		var cursoStore = new CursoStore();
		var materiaStore = new MateriaStore();
		var catedraStore = new CatedraStore();
		var viewModel = new CatedrasSinDocenteViewModel(servicio, new DialogServiceFalso(),
			new NavegacionFalsa<GestionDocentesViewModel>(), situacionRevista, cursoStore, materiaStore, catedraStore, new DesignacionStore());

		await viewModel.CargarCommandAsync.ExecuteAsync(null);
		viewModel.Seleccionada = viewModel.Catedras.ShouldHaveSingleItem();
		viewModel.AbrirCommand.Execute(null);

		catedraStore.Catedra.ShouldBe(response.CatedraID);
		materiaStore.Materia.ShouldBe(new MateriaSeleccionada(response.CursoID, response.MateriaID, response.Materia));
		cursoStore.Curso.ShouldBe(new CursoSeleccionado(response.CursoID, response.Grado, response.NivelEducativo));
		situacionRevista.Llamadas.ShouldBe(1);
	}

	[Fact]
	public async Task Sin_catedras_pendientes_muestra_el_aviso_y_no_ofrece_abrir()
	{
		var servicio = Substitute.For<IServicioCatedra>();
		servicio.ListarCatedrasSinDocenteEnFuncionesAsync()
				.Returns(Task.FromResult<IReadOnlyCollection<CatedraSinDocenteEnFuncionesResponse>>(Array.Empty<CatedraSinDocenteEnFuncionesResponse>()));
		var viewModel = new CatedrasSinDocenteViewModel(servicio, new DialogServiceFalso(),
			new NavegacionFalsa<GestionDocentesViewModel>(), new NavegacionFalsa<GestionSituacionRevistaViewModel>(),
			new CursoStore(), new MateriaStore(), new CatedraStore(), new DesignacionStore());

		await viewModel.CargarCommandAsync.ExecuteAsync(null);

		viewModel.SinPendientes.ShouldBeTrue();
		viewModel.AbrirCommand.CanExecute(null).ShouldBeFalse();
	}

	/// <summary>
	/// El docente que viene de su ficha cruza un solo salto: el store se vacía al entrar (si el usuario
	/// se va por el menú no queda colgado) y se repone recién al abrir la cátedra.
	/// </summary>
	[Fact]
	public async Task El_docente_a_designar_se_toma_al_entrar_y_se_repone_al_abrir_la_catedra()
	{
		var servicio = Substitute.For<IServicioCatedra>();
		servicio.ListarCatedrasSinDocenteEnFuncionesAsync()
				.Returns(Task.FromResult<IReadOnlyCollection<CatedraSinDocenteEnFuncionesResponse>>(new[] { Catedra() }));
		var docenteID = Guid.NewGuid();
		var designacion = new DesignacionStore { DocenteID = docenteID, NombreCompleto = "Luna, Ana" };
		var situacionRevista = new NavegacionFalsa<GestionSituacionRevistaViewModel>();
		Guid? enElStoreAlNavegar = null;
		situacionRevista.AlNavegar = () => enElStoreAlNavegar = designacion.DocenteID;

		var viewModel = new CatedrasSinDocenteViewModel(servicio, new DialogServiceFalso(),
			new NavegacionFalsa<GestionDocentesViewModel>(), situacionRevista,
			new CursoStore(), new MateriaStore(), new CatedraStore(), designacion);

		viewModel.Designando.ShouldBe("Luna, Ana");
		designacion.DocenteID.ShouldBeNull();

		await viewModel.CargarCommandAsync.ExecuteAsync(null);
		viewModel.Seleccionada = viewModel.Catedras.ShouldHaveSingleItem();
		viewModel.AbrirCommand.Execute(null);

		enElStoreAlNavegar.ShouldBe(docenteID);
	}
}
