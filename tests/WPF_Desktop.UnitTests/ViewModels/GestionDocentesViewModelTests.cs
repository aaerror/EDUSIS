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
		new(Guid.NewGuid(), $"Docente {legajo}", "30111222", "20301112229", legajo, DateTime.Today.AddYears(-2),
			activo ? null : DateTime.Today, activo);

	private static ImpactoDesafectacionDocenteResponse Impacto(int divisiones = 0) =>
		new(DesignacionesVigentes: 0, DivisionesACargo: divisiones, EsElUltimoAdministrador: false,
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

	#region Panel de alertas (UI-84)
	private static AlertasDocentesResponse Alertas(Guid[]? sinPuesto = null, Guid[]? licenciasVencidas = null) =>
		new(PuestosPendientesDeActivar: Array.Empty<Guid>(),
			PuestosPendientesAFuturo: Array.Empty<Guid>(),
			LicenciasVencidas: licenciasVencidas ?? Array.Empty<Guid>(),
			LicenciasPorVencer: Array.Empty<Guid>(),
			SinPuesto: sinPuesto ?? Array.Empty<Guid>(),
			ProximosAJubilarse: Array.Empty<Guid>(),
			DiasDeAvisoDeVencimiento: 7,
			MesesDeAvisoDeJubilacion: 12);

	[Fact]
	public async Task El_panel_muestra_solo_las_alertas_con_algun_docente()
	{
		var contexto = new Contexto();
		var legajo = Legajo("100001", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(Task.FromResult(Alertas(sinPuesto: new[] { legajo.DocenteID })));

		await contexto.CargarAsync(legajo);

		contexto.ViewModel.HayAlertas.ShouldBeTrue();
		var alerta = contexto.ViewModel.Alertas.ShouldHaveSingleItem();
		alerta.Leyenda.ShouldBe("Sin puesto");
		alerta.Cantidad.ShouldBe(1);
	}

	[Fact]
	public async Task Aplicar_una_alerta_filtra_el_indice_y_volver_a_elegirla_lo_levanta()
	{
		var contexto = new Contexto();
		var afectado = Legajo("100001", activo: true);
		var otro = Legajo("100002", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(Task.FromResult(Alertas(sinPuesto: new[] { afectado.DocenteID })));
		await contexto.CargarAsync(afectado, otro);
		var alerta = contexto.ViewModel.Alertas.Single();

		contexto.ViewModel.AplicarAlertaCommand.Execute(alerta);

		contexto.ViewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Single().DocenteID.ShouldBe(afectado.DocenteID);
		contexto.ViewModel.Resumen.ShouldBe("1 de 2");

		contexto.ViewModel.AplicarAlertaCommand.Execute(alerta);

		contexto.ViewModel.HayAlertaAplicada.ShouldBeFalse();
		contexto.ViewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Count().ShouldBe(2);
	}

	[Fact]
	public async Task Aplicar_una_alerta_que_no_incluye_al_seleccionado_lo_deselecciona()
	{
		var contexto = new Contexto();
		var afectado = Legajo("100001", activo: true);
		var otro = Legajo("100002", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(Task.FromResult(Alertas(sinPuesto: new[] { afectado.DocenteID })));
		await contexto.CargarAsync(afectado, otro);
		contexto.ViewModel.LegajoDocenteSeleccionado = contexto.ViewModel.LegajosDocentes.Single(x => x.DocenteID == otro.DocenteID);

		contexto.ViewModel.AplicarAlertaCommand.Execute(contexto.ViewModel.Alertas.Single());

		contexto.ViewModel.LegajoDocenteSeleccionado.ShouldBeNull();
	}

	/// <remarks>
	/// Después de desafectar o reactivar el índice se recarga: el filtro elegido sobrevive si la
	/// alerta sigue teniendo docentes, y se levanta si se quedó sin ninguno.
	/// </remarks>
	[Fact]
	public async Task Al_recargar_la_alerta_aplicada_se_conserva_si_sigue_teniendo_docentes()
	{
		var contexto = new Contexto();
		var a = Legajo("100001", activo: true);
		var b = Legajo("100002", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(
			Task.FromResult(Alertas(sinPuesto: new[] { a.DocenteID }, licenciasVencidas: new[] { b.DocenteID })),
			Task.FromResult(Alertas(sinPuesto: new[] { a.DocenteID })));
		await contexto.CargarAsync(a, b);
		contexto.ViewModel.AplicarAlertaCommand.Execute(contexto.ViewModel.Alertas.Single(x => x.Leyenda == "Sin puesto"));

		await contexto.CargarAsync(a, b);

		contexto.ViewModel.AlertaAplicada.ShouldNotBeNull().Leyenda.ShouldBe("Sin puesto");
		contexto.ViewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Single().DocenteID.ShouldBe(a.DocenteID);
	}

	[Fact]
	public async Task Al_recargar_una_alerta_que_quedo_sin_docentes_se_levanta_el_filtro()
	{
		var contexto = new Contexto();
		var a = Legajo("100001", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(
			Task.FromResult(Alertas(sinPuesto: new[] { a.DocenteID })),
			Task.FromResult(Alertas()));
		await contexto.CargarAsync(a);
		contexto.ViewModel.AplicarAlertaCommand.Execute(contexto.ViewModel.Alertas.Single());

		await contexto.CargarAsync(a);

		contexto.ViewModel.HayAlertas.ShouldBeFalse();
		contexto.ViewModel.HayAlertaAplicada.ShouldBeFalse();
		contexto.ViewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Count().ShouldBe(1);
	}

	[Fact]
	public async Task Si_la_consulta_de_alertas_falla_el_panel_queda_oculto_sin_dialogo_de_error()
	{
		var contexto = new Contexto();
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(Task.FromException<AlertasDocentesResponse>(new InvalidOperationException("sin base")));

		await contexto.CargarAsync(Legajo("100001", activo: true));

		contexto.ViewModel.HayAlertas.ShouldBeFalse();
		contexto.Dialogos.Errores.ShouldBeEmpty();
	}
	#endregion

	[Fact]
	public void La_consecuencia_de_la_baja_enumera_lo_que_se_cierra()
	{
		var texto = GestionDocentesViewModel.DescribirConsecuenciaDeDesafectacion(
			new ImpactoDesafectacionDocenteResponse(0, 0, false, PuestosActivos: 2, PuestosPendientes: 1, LicenciasPendientes: 0, LicenciasEnCurso: 1),
			"100001");

		texto.ShouldContain("se rescinden 2 puestos activos");
		texto.ShouldContain("se elimina 1 puesto pendiente");
		texto.ShouldContain("se finaliza 1 licencia en curso");
	}
}
