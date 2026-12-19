using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Requests;
using Core.ServicioCatedras.DTOs.Responses;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioLicencias;
using Core.ServicioLicencias.DTOs.Requests;
using Core.ServicioLicencias.DTOs.Responses;
using Domain.Licencias;
using Domain.Usuarios;
using NSubstitute;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias.SituacionRevista;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// <see cref="GestionLicenciasViewModel"/>: el panel de la licencia en curso (reintegro, prórroga,
/// fecha de fin, indefinida). Qué se ofrece según la licencia elegida y qué request sale.
/// </summary>
public class GestionLicenciasViewModelTests
{
	private sealed class Contexto
	{
		public IServicioLicencia Servicio { get; } = Substitute.For<IServicioLicencia>();
		public IServicioCatedra Catedras { get; } = Substitute.For<IServicioCatedra>();
		public DialogServiceFalso Dialogos { get; } = new();
		public Guid DocenteID { get; } = Guid.NewGuid();
		public GestionLicenciasViewModel ViewModel { get; }

		public Contexto(params Permiso[] permisos)
		{
			Devolver();
			DevolverCatedrasSinCubrir();
			var legajo = new LegajoStore { PersonaID = DocenteID };
			var catedrasSinCubrir = new CatedrasSinCubrirViewModel(Catedras, new NavegacionFalsa<GestionSituacionRevistaViewModel>(),
																   new CursoStore(), new MateriaStore(), new CatedraStore());
			ViewModel = new GestionLicenciasViewModel(Servicio, Dialogos, new NavegacionFalsa<GestionDocentesViewModel>(), legajo,
													  permisos.Length == 0 ? new SesionFalsa() : new SesionFalsa(permisos),
													  catedrasSinCubrir, FichaDePrueba.Nueva(legajo));
		}

		public void DevolverCatedrasSinCubrir(params CatedraSinDocenteEnFuncionesResponse[] catedras) =>
			Catedras.ListarCatedrasSinDocenteSegunDocenteAsync(Arg.Any<ListarCatedrasSegunDocenteRequest>())
					.Returns(Task.FromResult<IReadOnlyCollection<CatedraSinDocenteEnFuncionesResponse>>(catedras.ToList()));

		public void Devolver(params LicenciaResponse[] licencias) =>
			Servicio.BuscarLicenciasSegunDocenteAsync(Arg.Any<DocenteIDRequest>())
					.Returns(Task.FromResult<IReadOnlyCollection<LicenciaResponse>>(licencias.ToList()));

		public async Task ElegirAsync(LicenciaResponse licencia)
		{
			Devolver(licencia);
			await ViewModel.CargarLicenciasCommandAsync.ExecuteAsync(null);
			ViewModel.LicenciaSeleccionada = ViewModel.Licencias.Single();
		}
	}

	private static LicenciaResponse Licencia(string estado, DateTime? fin, string articulo = nameof(Articulo.AccidenteDeTrabajo), bool vencida = false) =>
		new(Guid.NewGuid(), Guid.NewGuid(), articulo, estado, fin.HasValue ? 5 : 0, DateTime.Today.AddDays(-4), fin, "obs", vencida);

	/// <summary>
	/// UI-81: aprobar releva al docente sin que la pantalla lo dijera. Ahora el aviso cuenta las
	/// cátedras que quedaron sin nadie frente al curso y el panel las lista para ir a cada una.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Aprobar_lista_las_catedras_que_quedaron_sin_docente_en_funciones()
	{
		var contexto = new Contexto(Permiso.ResolverLicencias);
		contexto.DevolverCatedrasSinCubrir(
			new CatedraSinDocenteEnFuncionesResponse(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Primero", "Secundario",
				"Matemática", "1° Año A", 4, Ocupante: "Soto, Ana", Suplente: null),
			new CatedraSinDocenteEnFuncionesResponse(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Segundo", "Secundario",
				"Física", "2° Año B", 3, Ocupante: "Soto, Ana", Suplente: "Ríos, Juan"));
		await contexto.ElegirAsync(Licencia(nameof(Estado.Pendiente), DateTime.Today.AddDays(1)));

		await contexto.ViewModel.GuardarCommandAsync.ExecuteAsync("Aprobar");

		contexto.ViewModel.CatedrasSinCubrir.Catedras.Count.ShouldBe(2);
		contexto.Dialogos.Informaciones.ShouldHaveSingleItem().Mensaje.ShouldContain("Quedaron 2 cátedras sin docente en funciones");
		await contexto.Catedras.Received(1).ListarCatedrasSinDocenteSegunDocenteAsync(new ListarCatedrasSegunDocenteRequest(contexto.DocenteID));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Aprobar_sin_catedras_afectadas_no_muestra_el_panel()
	{
		var contexto = new Contexto(Permiso.ResolverLicencias);
		await contexto.ElegirAsync(Licencia(nameof(Estado.Pendiente), DateTime.Today.AddDays(1)));

		await contexto.ViewModel.GuardarCommandAsync.ExecuteAsync("Aprobar");

		contexto.ViewModel.CatedrasSinCubrir.HayCatedras.ShouldBeFalse();
		contexto.Dialogos.Informaciones.ShouldHaveSingleItem().Mensaje.ShouldNotContain("cátedra");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Una_pendiente_no_muestra_el_panel_de_licencia_en_curso()
	{
		var contexto = new Contexto();

		await contexto.ElegirAsync(Licencia(nameof(Estado.Pendiente), DateTime.Today));

		contexto.ViewModel.MostrarLicenciaEnCurso.ShouldBeFalse();
		contexto.ViewModel.GuardarCommandAsync.CanExecute("Finalizar").ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Una_aprobada_con_fin_ofrece_reintegro_y_prorroga_pero_no_fijar_fin()
	{
		var contexto = new Contexto();

		await contexto.ElegirAsync(Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(3)));

		contexto.ViewModel.MostrarLicenciaEnCurso.ShouldBeTrue();
		contexto.ViewModel.PuedeProrrogar.ShouldBeTrue();
		contexto.ViewModel.PuedeFijarFechaDeFin.ShouldBeFalse();
		contexto.ViewModel.GuardarCommandAsync.CanExecute("Finalizar").ShouldBeTrue();
		contexto.ViewModel.GuardarCommandAsync.CanExecute("Prorrogar").ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Una_aprobada_indefinida_ofrece_fijar_fin_solo_con_una_fecha_posterior_a_hoy()
	{
		var contexto = new Contexto();
		await contexto.ElegirAsync(Licencia(nameof(Estado.Activa), null));

		contexto.ViewModel.PuedeFijarFechaDeFin.ShouldBeTrue();
		contexto.ViewModel.PuedeProrrogar.ShouldBeFalse();
		contexto.ViewModel.GuardarCommandAsync.CanExecute("FijarFin").ShouldBeFalse();

		contexto.ViewModel.FechaDeFin = DateTime.Today;
		contexto.ViewModel.GuardarCommandAsync.CanExecute("FijarFin").ShouldBeFalse();

		contexto.ViewModel.FechaDeFin = DateTime.Today.AddDays(1);
		contexto.ViewModel.GuardarCommandAsync.CanExecute("FijarFin").ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Declarar_indefinida_se_ofrece_solo_en_un_articulo_de_plazo_abierto()
	{
		var abierto = new Contexto();
		await abierto.ElegirAsync(Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(3), nameof(Articulo.AccidenteDeTrabajo)));
		var conPlazo = new Contexto();
		await conPlazo.ElegirAsync(Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(3), nameof(Articulo.EnfermedadCortoTratamiento)));

		abierto.ViewModel.PuedeDeclararIndefinida.ShouldBeTrue();
		conPlazo.ViewModel.PuedeDeclararIndefinida.ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Sin_el_permiso_del_articulo_no_se_muestra_el_panel()
	{
		var contexto = new Contexto(Permiso.GestionarDocentes, Permiso.ResolverLicencias);

		await contexto.ElegirAsync(Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(3), nameof(Articulo.OtrasCausas)));

		contexto.ViewModel.MostrarLicenciaEnCurso.ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Una_vencida_se_marca_y_admite_el_reintegro()
	{
		var contexto = new Contexto();

		await contexto.ElegirAsync(Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(-1), vencida: true));

		contexto.ViewModel.LicenciaSeleccionada.EtiquetaEstado.ShouldBe("Vencida");
		contexto.ViewModel.GuardarCommandAsync.CanExecute("Finalizar").ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Registrar_el_reintegro_finaliza_la_licencia_del_docente()
	{
		var contexto = new Contexto();
		var licencia = Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(3));
		await contexto.ElegirAsync(licencia);

		await contexto.ViewModel.GuardarCommandAsync.ExecuteAsync("Finalizar");

		await contexto.Servicio.Received(1).FinalizarLicencia(new FinalizarLicenciaRequest(licencia.LicenciaID, contexto.DocenteID));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Prorrogar_manda_los_dias_escritos()
	{
		var contexto = new Contexto();
		var licencia = Licencia(nameof(Estado.Activa), DateTime.Today.AddDays(3));
		await contexto.ElegirAsync(licencia);
		contexto.ViewModel.DiasDeProrroga = 7;

		await contexto.ViewModel.GuardarCommandAsync.ExecuteAsync("Prorrogar");

		await contexto.Servicio.Received(1).ExtenderLicencia(new ExtenderLicenciaRequest(licencia.LicenciaID, contexto.DocenteID, 7));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Rechazar_una_pendiente_usa_el_parametro_Rechazar()
	{
		var contexto = new Contexto();
		await contexto.ElegirAsync(Licencia(nameof(Estado.Pendiente), DateTime.Today));

		contexto.ViewModel.GuardarCommandAsync.CanExecute("Rechazar").ShouldBeTrue();
		contexto.ViewModel.GuardarCommandAsync.CanExecute("Cancelar").ShouldBeFalse();
	}

	/// <remarks>
	/// Regresión: en un alta el [Required] del artículo no se había evaluado, HasErrors era false y
	/// la solicitud llegaba a Core sin artículo.
	/// </remarks>
	/// <summary>
	/// A un suplente el formulario le propone los días de su régimen: sin esto proponía los 15 días
	/// de matrimonio del régimen general y el dominio los rechazaba al guardar.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Una_licencia_nueva_toma_el_regimen_del_docente_para_proponer_los_dias()
	{
		var contexto = new Contexto();
		contexto.Servicio.ConsultarRegimenAsync(Arg.Any<ConsultarRegimenRequest>())
						 .Returns(Task.FromResult(RegimenesDeLicencia.Suplente));

		contexto.ViewModel.RegistrarCommand.Execute("Nueva");
		await contexto.ViewModel.ConsultaDeRegimen;
		contexto.ViewModel.LicenciaSeleccionada.Articulo = nameof(Articulo.MatrimonioPropio);

		contexto.ViewModel.LicenciaSeleccionada.Regimen.ShouldBe(RegimenesDeLicencia.Suplente);
		contexto.ViewModel.LicenciaSeleccionada.Dias.ShouldBe(6);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Registrar_una_licencia_nueva_exige_elegir_el_articulo()
	{
		var contexto = new Contexto();
		contexto.ViewModel.RegistrarCommand.Execute("Nueva");

		contexto.ViewModel.GuardarCommandAsync.CanExecute("Nueva").ShouldBeFalse();

		contexto.ViewModel.LicenciaSeleccionada.Articulo = nameof(Articulo.AccidenteDeTrabajo);

		contexto.ViewModel.GuardarCommandAsync.CanExecute("Nueva").ShouldBeTrue();
	}

	/// <remarks>
	/// Regresión: el padre no escuchaba a la licencia seleccionada y el botón quedaba con el estado
	/// del momento en que se la asignó.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Editar_la_licencia_seleccionada_vuelve_a_evaluar_el_guardado()
	{
		var contexto = new Contexto();
		contexto.ViewModel.RegistrarCommand.Execute("Nueva");
		var avisos = 0;
		contexto.ViewModel.GuardarCommandAsync.CanExecuteChanged += (_, _) => avisos++;

		contexto.ViewModel.LicenciaSeleccionada.Articulo = nameof(Articulo.AccidenteDeTrabajo);
		contexto.ViewModel.LicenciaSeleccionada.Observacion = new string('x', 251);

		avisos.ShouldBeGreaterThan(0);
		contexto.ViewModel.GuardarCommandAsync.CanExecute("Nueva").ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Una_licencia_reemplazada_ya_no_reevalua_el_guardado()
	{
		var contexto = new Contexto();
		contexto.ViewModel.RegistrarCommand.Execute("Nueva");
		var anterior = contexto.ViewModel.LicenciaSeleccionada;
		contexto.ViewModel.RegistrarCommand.Execute("Nueva");
		var avisos = 0;
		contexto.ViewModel.GuardarCommandAsync.CanExecuteChanged += (_, _) => avisos++;

		anterior.Articulo = nameof(Articulo.AccidenteDeTrabajo);

		avisos.ShouldBe(0);
	}

	/// <remarks>Regresión: el rechazo cerraba el formulario, se perdía lo cargado y la pantalla quedaba en blanco.</remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Un_alta_rechazada_conserva_el_formulario_y_una_aceptada_lo_cierra()
	{
		var contexto = new Contexto();
		contexto.ViewModel.RegistrarCommand.Execute("Nueva");
		var licencia = contexto.ViewModel.LicenciaSeleccionada;
		licencia!.Articulo = nameof(Articulo.EnfermedadCortoTratamiento);
		contexto.Servicio.SolicitarLicencia(Arg.Any<NuevaSolicitudLicenciaRequest>())
						 .Returns(Task.FromException(new InvalidOperationException("rechazo")));

		await contexto.ViewModel.GuardarCommandAsync.ExecuteAsync("Nueva");

		contexto.ViewModel.HabilitarUpsert.ShouldBeTrue();
		contexto.ViewModel.HabilitarRegistro.ShouldBeTrue();
		contexto.ViewModel.LicenciaSeleccionada.ShouldBeSameAs(licencia);

		contexto.Servicio.SolicitarLicencia(Arg.Any<NuevaSolicitudLicenciaRequest>()).Returns(Task.CompletedTask);
		await contexto.ViewModel.GuardarCommandAsync.ExecuteAsync("Nueva");

		contexto.ViewModel.HabilitarUpsert.ShouldBeFalse();
		contexto.ViewModel.HabilitarRegistro.ShouldBeFalse();
	}
}
