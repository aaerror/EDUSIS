using Core.ServicioCatedras;
using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using NSubstitute;
using Shouldly;
using System.Linq;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using WPF_Desktop.ViewModels.Docentes.Puestos;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Índice de docentes: desafectados visibles a pedido, baja que explica sus bloqueos y reactivación.
/// </summary>
[Trait("Categoria", "Unidad")]
public class GestionDocentesViewModelTests
{
	private sealed class Contexto
	{
		public IServicioDocente Servicio { get; } = Substitute.For<IServicioDocente>();
		public DialogServiceFalso Dialogos { get; } = new();
		public GestionDocentesViewModel ViewModel { get; }

		public Contexto()
		{
			ViewModel = new GestionDocentesViewModel(Servicio, Dialogos,
				new NavegacionFalsa<RegistrarDocenteViewModel>(),
				new NavegacionFalsa<PerfilDocenteViewModel>(),
				new NavegacionFalsa<GestionPuestosViewModel>(),
				new NavegacionFalsa<GestionLicenciasViewModel>(),
				CatedrasSinDocente,
				Catedras,
				new LegajoStore(), new SesionFalsa());
		}

		public IServicioCatedra Catedras { get; } = Substitute.For<IServicioCatedra>();
		public NavegacionFalsa<CatedrasSinDocenteViewModel> CatedrasSinDocente { get; } = new();

		public async Task CargarAsync(params LegajoDocenteResponse[] legajos)
		{
			Servicio.ListarDocentesAsync()
					.Returns(Task.FromResult<IReadOnlyCollection<LegajoDocenteResponse>>(legajos.ToList()));
			await ViewModel.CargarCommandAsync.ExecuteAsync(null);
		}
	}

	private static LegajoDocenteResponse Legajo(string legajo, bool activo) =>
		new(Guid.NewGuid(), $"Docente { legajo }", "30111222", "20301112229", legajo, DateTime.Today.AddYears(-2),
			activo ? null : DateTime.Today, activo);

	private static ImpactoDesafectacionDocenteResponse Impacto(int divisiones = 0) =>
		new(DesignacionesVigentes: 0, DivisionesACargo: divisiones, EsElUltimoAdministrador: false, LicenciasAprobadasSinIniciar: 0,
			PuestosActivos: 1, PuestosPendientes: 0, LicenciasPendientes: 0, LicenciasEnCurso: 0);

	/// <remarks>
	/// Regresión: el índice traía sólo activos y un desafectado no tenía cómo encontrarse.
	/// </remarks>
	[Fact]
	public async Task El_indicador_de_catedras_sin_docente_aparece_solo_si_hay_alguna_y_lleva_al_listado()
	{
		var contexto = new Contexto();
		contexto.Catedras.ContarCatedrasSinDocenteEnFuncionesAsync().Returns(Task.FromResult(2));

		await contexto.CargarAsync();

		contexto.ViewModel.HayCatedrasSinDocente.ShouldBeTrue();
		contexto.ViewModel.LeyendaCatedrasSinDocente.ShouldBe("2 cátedras sin docente en funciones");
		contexto.ViewModel.VerCatedrasSinDocenteCommand.Execute(null);
		contexto.CatedrasSinDocente.Llamadas.ShouldBe(1);
	}

	[Fact]
	public async Task Sin_catedras_sin_docente_el_indicador_queda_oculto()
	{
		var contexto = new Contexto();
		contexto.Catedras.ContarCatedrasSinDocenteEnFuncionesAsync().Returns(Task.FromResult(0));

		await contexto.CargarAsync();

		contexto.ViewModel.HayCatedrasSinDocente.ShouldBeFalse();
		contexto.ViewModel.VerCatedrasSinDocenteCommand.CanExecute(null).ShouldBeFalse();
	}

	[Fact]
	public async Task Los_desafectados_se_ocultan_por_defecto_y_aparecen_al_pedirlos()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(Legajo("100001", activo: true), Legajo("100002", activo: false));

		contexto.ViewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Count().ShouldBe(1);

		contexto.ViewModel.MostrarDesafectados = true;

		contexto.ViewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Count().ShouldBe(2);
	}

	[Fact]
	public async Task Reactivar_solo_se_ofrece_para_un_desafectado_y_Desafectar_solo_para_un_activo()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(Legajo("100001", activo: true), Legajo("100002", activo: false));
		contexto.ViewModel.MostrarDesafectados = true;
		var legajos = contexto.ViewModel.LegajosDocentes;

		contexto.ViewModel.LegajoDocenteSeleccionado = legajos.Single(x => x.EstaActivo);
		contexto.ViewModel.DesafectarCommand.CanExecute(null).ShouldBeTrue();
		contexto.ViewModel.ReactivarCommand.CanExecute(null).ShouldBeFalse();

		contexto.ViewModel.LegajoDocenteSeleccionado = legajos.Single(x => !x.EstaActivo);
		contexto.ViewModel.DesafectarCommand.CanExecute(null).ShouldBeFalse();
		contexto.ViewModel.ReactivarCommand.CanExecute(null).ShouldBeTrue();
	}

	/// <remarks>
	/// Si Core va a rechazar la baja no se pide confirmación: se explica qué resolver antes.
	/// </remarks>
	[Fact]
	public async Task Desafectar_bloqueado_explica_el_motivo_y_no_llama_a_Core()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(Legajo("100001", activo: true));
		contexto.ViewModel.LegajoDocenteSeleccionado = contexto.ViewModel.LegajosDocentes.Single();
		contexto.Servicio.ConsultarImpactoDesafectacionDocenteAsync(Arg.Any<DocenteIDRequest>())
						 .Returns(Task.FromResult(Impacto(divisiones: 2)));

		await contexto.ViewModel.DesafectarCommand.ExecuteAsync(null);

		contexto.Dialogos.Advertencias.ShouldHaveSingleItem().Mensaje.ShouldContain("preceptor de 2 divisiones");
		contexto.Dialogos.Solicitudes.ShouldBeEmpty();
		await contexto.Servicio.DidNotReceive().DesafectarDocenteAsync(Arg.Any<DocenteIDRequest>());
	}

	[Fact]
	public void La_consecuencia_de_la_baja_enumera_lo_que_se_cierra()
	{
		var texto = GestionDocentesViewModel.DescribirConsecuenciaDeDesafectacion(
			new ImpactoDesafectacionDocenteResponse(0, 0, false, 0, PuestosActivos: 2, PuestosPendientes: 1, LicenciasPendientes: 0, LicenciasEnCurso: 1),
			"100001");

		texto.ShouldContain("se rescinden 2 puestos activos");
		texto.ShouldContain("se elimina 1 puesto pendiente");
		texto.ShouldContain("se finaliza 1 licencia en curso");
	}
}
