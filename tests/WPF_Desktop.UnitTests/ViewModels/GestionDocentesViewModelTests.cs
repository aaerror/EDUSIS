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

	private static LegajoDocenteResponse ConPuestos(string legajo, string nombre, string cuil, bool enLicencia, params (string Posicion, string Estado)[] puestos) =>
		new(Guid.NewGuid(), nombre, cuil.Substring(2, 8), cuil, legajo, DateTime.Today.AddYears(-2), null, true,
			puestos.Select(x => new PuestoEnIndiceResponse(x.Posicion, x.Estado)).ToList(), enLicencia);

	private static IReadOnlyList<string> Visibles(GestionDocentesViewModel viewModel) =>
		viewModel.DocentesFiltrados.Cast<LegajoDocenteViewModel>().Select(x => x.Legajo).ToList();

	#region Índice (filtro, orden y lista vacía)
	[Fact]
	public async Task El_filtro_encuentra_por_CUIL_con_o_sin_guiones()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(
			ConPuestos("100001", "Luna, Ana", "27301112224", false),
			ConPuestos("100002", "Sol, Juan", "20288877763", false));

		contexto.ViewModel.Termino = "27-30111222-4";

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001" });
	}

	/// <summary>
	/// Posición y estado se cumplen en el mismo puesto: el profesor en ejercicio que espera un cargo
	/// de preceptor no es un "profesor pendiente".
	/// </summary>
	[Fact]
	public async Task Posicion_y_estado_se_cumplen_en_el_mismo_puesto()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(
			ConPuestos("100001", "Luna, Ana", "27301112224", false, ("Profesor", "Activo"), ("Preceptor", "Pendiente")),
			ConPuestos("100002", "Sol, Juan", "20288877763", false, ("Profesor", "Pendiente")));

		contexto.ViewModel.PosicionFiltrada = "Profesor";
		contexto.ViewModel.EstadoFiltrado = GestionDocentesViewModel.PENDIENTE;

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100002" });

		contexto.ViewModel.PosicionFiltrada = GestionDocentesViewModel.TODAS;

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001", "100002" }, ignoreOrder: true);
	}

	[Fact]
	public async Task La_fila_marca_la_licencia_en_curso_y_el_puesto_pendiente()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(ConPuestos("100001", "Luna, Ana", "27301112224", true, ("Profesor", "Activo"), ("Preceptor", "Pendiente")));

		var fila = contexto.ViewModel.LegajosDocentes.ShouldHaveSingleItem();
		fila.EnLicencia.ShouldBeTrue();
		fila.TienePuestoPendiente.ShouldBeTrue();
		fila.Posiciones.ShouldBe("Profesor, Preceptor");
	}

	[Fact]
	public async Task El_selector_ordena_por_apellido_o_legajo_en_los_dos_sentidos()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(
			ConPuestos("100002", "Abal, Ana", "27301112224", false),
			ConPuestos("100001", "Zárate, Juan", "20288877763", false));

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100002", "100001" });

		contexto.ViewModel.OrdenElegido = GestionDocentesViewModel.ORDEN_APELLIDO_DESCENDENTE;
		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001", "100002" });

		contexto.ViewModel.OrdenElegido = GestionDocentesViewModel.ORDEN_LEGAJO_DESCENDENTE;
		Visibles(contexto.ViewModel).ShouldBe(new[] { "100002", "100001" });

		contexto.ViewModel.OrdenElegido = GestionDocentesViewModel.ORDEN_LEGAJO_ASCENDENTE;
		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001", "100002" });
	}

	/// <remarks>
	/// Regresión: la lista vacía decía "no coincide con el filtro" aunque no hubiera ningún docente.
	/// </remarks>
	[Fact]
	public async Task La_lista_vacia_distingue_que_no_hay_docentes_de_que_nada_coincide()
	{
		var vacio = new Contexto();
		await vacio.CargarAsync();
		vacio.ViewModel.MensajeListaVacia.ShouldBe("Todavía no hay docentes registrados.");

		var conDocentes = new Contexto();
		await conDocentes.CargarAsync(ConPuestos("100001", "Luna, Ana", "27301112224", false));
		conDocentes.ViewModel.Termino = "zzz";
		conDocentes.ViewModel.MensajeListaVacia.ShouldBe("Ningún docente coincide con el filtro.");
	}

	[Fact]
	public async Task Limpiar_el_filtro_solo_se_ofrece_con_texto_y_lo_vacia()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(ConPuestos("100001", "Luna, Ana", "27301112224", false));

		contexto.ViewModel.LimpiarFiltroCommand.CanExecute(null).ShouldBeFalse();
		contexto.ViewModel.Termino = "zzz";
		contexto.ViewModel.LimpiarFiltroCommand.Execute(null);

		contexto.ViewModel.Termino.ShouldBeEmpty();
		Visibles(contexto.ViewModel).ShouldHaveSingleItem();
	}
	#endregion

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

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001" });

		contexto.ViewModel.EstadoFiltrado = GestionDocentesViewModel.DESAFECTADOS;

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100002" });
		contexto.ViewModel.Resumen.ShouldBe("1 desafectado");
	}

	/// <summary>
	/// La baja cierra los puestos y las alertas sólo cubren activos: combinados con "Desafectados"
	/// darían siempre una lista vacía.
	/// </summary>
	[Fact]
	public async Task Desafectados_excluye_la_posicion_y_la_alerta()
	{
		var contexto = new Contexto();
		var activo = Legajo("100001", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(Task.FromResult(Alertas(sinPuesto: new[] { activo.DocenteID })));
		await contexto.CargarAsync(activo, Legajo("100002", activo: false));
		contexto.ViewModel.PosicionFiltrada = "Profesor";
		contexto.ViewModel.AplicarAlertaCommand.Execute(contexto.ViewModel.Alertas.Single());

		contexto.ViewModel.EstadoFiltrado = GestionDocentesViewModel.DESAFECTADOS;

		contexto.ViewModel.PuedeFiltrarPorPosicion.ShouldBeFalse();
		contexto.ViewModel.HayAlertaAplicada.ShouldBeFalse();
		Visibles(contexto.ViewModel).ShouldBe(new[] { "100002" });

		contexto.ViewModel.AplicarAlertaCommand.Execute(contexto.ViewModel.Alertas.Single());

		contexto.ViewModel.EstadoFiltrado.ShouldBe(GestionDocentesViewModel.ACTIVOS);
		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001" });
	}

	[Fact]
	public async Task Quitar_los_filtros_vuelve_al_indice_completo_y_conserva_el_orden()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(Legajo("100001", activo: true), Legajo("100002", activo: false));
		contexto.ViewModel.OrdenElegido = GestionDocentesViewModel.ORDEN_LEGAJO_DESCENDENTE;
		contexto.ViewModel.QuitarFiltrosCommand.CanExecute(null).ShouldBeFalse();

		contexto.ViewModel.EstadoFiltrado = GestionDocentesViewModel.DESAFECTADOS;
		contexto.ViewModel.Termino = "zzz";
		contexto.ViewModel.QuitarFiltrosCommand.CanExecute(null).ShouldBeTrue();
		contexto.ViewModel.QuitarFiltrosCommand.Execute(null);

		Visibles(contexto.ViewModel).ShouldBe(new[] { "100001" });
		contexto.ViewModel.QuitarFiltrosCommand.CanExecute(null).ShouldBeFalse();
		contexto.ViewModel.OrdenElegido.ShouldBe(GestionDocentesViewModel.ORDEN_LEGAJO_DESCENDENTE);
	}

	[Fact]
	public async Task Reactivar_solo_se_ofrece_para_un_desafectado_y_Desafectar_solo_para_un_activo()
	{
		var contexto = new Contexto();
		await contexto.CargarAsync(Legajo("100001", activo: true), Legajo("100002", activo: false));
		var legajos = contexto.ViewModel.LegajosDocentes;

		contexto.ViewModel.LegajoDocenteSeleccionado = legajos.Single(x => x.EstaActivo);
		contexto.ViewModel.DesafectarCommand.CanExecute(null).ShouldBeTrue();
		contexto.ViewModel.ReactivarCommand.CanExecute(null).ShouldBeFalse();

		contexto.ViewModel.EstadoFiltrado = GestionDocentesViewModel.DESAFECTADOS;
		contexto.ViewModel.LegajoDocenteSeleccionado.ShouldBeNull();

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
	public async Task Lo_atrasado_y_lo_que_se_anticipa_van_en_grupos_distintos()
	{
		var contexto = new Contexto();
		var legajo = Legajo("100001", activo: true);
		contexto.Servicio.ConsultarAlertasDocentesAsync().Returns(Task.FromResult(
			Alertas(sinPuesto: new[] { legajo.DocenteID }) with { ProximosAJubilarse = new[] { legajo.DocenteID } }));

		await contexto.CargarAsync(legajo);

		contexto.ViewModel.AlertasUrgentes.Single().Leyenda.ShouldBe("Sin puesto");
		contexto.ViewModel.AlertasPrevistas.Single().Leyenda.ShouldBe("Próximo a jubilarse");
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
		alerta.EstaAplicada.ShouldBeTrue();

		contexto.ViewModel.AplicarAlertaCommand.Execute(alerta);

		contexto.ViewModel.HayAlertaAplicada.ShouldBeFalse();
		alerta.EstaAplicada.ShouldBeFalse();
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
		contexto.ViewModel.Alertas.Single().EstaAplicada.ShouldBeTrue();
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
