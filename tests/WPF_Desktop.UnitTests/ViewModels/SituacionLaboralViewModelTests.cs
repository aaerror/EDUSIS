using Core.ServicioCatedras.DTOs.Responses;
using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.ServicioLicencias.DTOs.Responses;
using Core.Shared.DTOs.Personas.Responses;
using Domain.Licencias;
using NSubstitute;
using Shouldly;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Docentes;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// UI-72: la situación laboral en el perfil del docente, en sólo lectura.
/// </summary>
[Trait("Categoria", "Unidad")]
public class SituacionLaboralViewModelTests
{
	private static ResumenDocenteResponse Resumen(CuentaDelDocenteResponse? cuenta = null, params DesignacionDelDocenteResponse[] designaciones) =>
		new(DocenteID: Guid.NewGuid(), Legajo: "123456", Activo: true,
			Puestos: new[] { new PuestoResponse(Guid.NewGuid(), "Activo", "Profesor", false, new DateTime(2025, 3, 1), null, true) },
			Licencias: new[] { new LicenciaResponse(Guid.NewGuid(), Guid.NewGuid(), nameof(Articulo.AccidenteDeTrabajo), "Pendiente", 0, DateTime.Today, null, null) },
			Designaciones: designaciones,
			Cuenta: cuenta);

	private static DesignacionDelDocenteResponse Designacion(bool enFunciones, int horas, params HorarioResponse[] horarios) =>
		new(Guid.NewGuid(), "Matemática", "1° Año A", "Titular", enFunciones, DateTime.Today, null, horas, horarios);

	[Fact]
	public void Sin_cuenta_lo_dice_y_con_cuenta_nombra_usuario_y_roles()
	{
		new SituacionLaboralViewModel(Resumen()).Cuenta.ShouldBe("Sin cuenta");
		new SituacionLaboralViewModel(Resumen(new CuentaDelDocenteResponse("ana.soto", new[] { "Docente", "Preceptoría" })))
			.Cuenta.ShouldBe("ana.soto (Docente, Preceptoría)");
	}

	[Fact]
	public void La_carga_horaria_distingue_las_horas_designadas_de_las_que_estan_en_funciones()
	{
		var situacion = new SituacionLaboralViewModel(Resumen(null, Designacion(true, 4), Designacion(false, 3)));

		situacion.CargaHoraria.ShouldBe("7 horas cátedra designadas, 4 en funciones");
		situacion.Designaciones.Select(x => x.Funciones).ShouldBe(new[] { "En funciones", "Sin funciones" });
	}

	[Fact]
	public void Los_horarios_se_resumen_con_el_dia_abreviado_y_acentuado()
	{
		var situacion = new SituacionLaboralViewModel(Resumen(null, Designacion(true, 2,
			new HorarioResponse("Mañana", "Lunes", new TimeOnly(7, 30), new TimeOnly(8, 10)),
			new HorarioResponse("Mañana", "Miercoles", new TimeOnly(9, 0), new TimeOnly(9, 40)))));

		situacion.Designaciones.ShouldHaveSingleItem().Horarios.ShouldBe("Lun 07:30–08:10 · Mié 09:00–09:40");
	}

	[Fact]
	public void Sin_designaciones_lo_dice_en_la_carga_horaria() =>
		new SituacionLaboralViewModel(Resumen()).CargaHoraria.ShouldBe("Sin designaciones vigentes");

	/// <remarks>
	/// La situación laboral es un agregado del perfil: si su consulta falla, el perfil se ve igual y
	/// el error se nombra aparte.
	/// </remarks>
	[Fact]
	public async Task Si_falla_la_situacion_laboral_el_perfil_carga_igual()
	{
		var servicio = Substitute.For<IServicioDocente>();
		var perfil = new PerfilDocenteResponse(Guid.NewGuid(),
			new DatosPersonalesResponse("Soto", "Ana", "30111222", "Femenino", new DateTime(1980, 1, 1), "Argentina"),
			new DomicilioResponse("Calle", "100", "Casa", "", "Córdoba", "Córdoba", "Argentina"),
			new ContactoResponse("3510000000", "ana@edu.ar"));
		servicio.VerPerfilDocenteAsync(Arg.Any<DocenteIDRequest>()).Returns(Task.FromResult(perfil));
		servicio.VerResumenDocenteAsync(Arg.Any<DocenteIDRequest>())
				.Returns<Task<ResumenDocenteResponse>>(_ => throw new InvalidOperationException("sin conexión"));
		var dialogos = new DialogServiceFalso();
		var viewModel = new PerfilDocenteViewModel(servicio, dialogos, new NavegacionFalsa<GestionDocentesViewModel>(),
			new LegajoStore { PersonaID = Guid.NewGuid(), Documento = "30111222" }, new SesionFalsa(), FichaDePrueba.Nueva());

		await viewModel.CargarPerfilCommandAsync.ExecuteAsync(null);

		viewModel.Docente.ShouldBe(perfil);
		viewModel.SituacionLaboral.ShouldBeNull();
		dialogos.Errores.ShouldHaveSingleItem().Titulo.ShouldBe("No se pudo cargar la situación laboral del docente");
	}

	[Fact]
	public async Task Al_cargar_el_perfil_carga_tambien_la_situacion_laboral()
	{
		var servicio = Substitute.For<IServicioDocente>();
		servicio.VerResumenDocenteAsync(Arg.Any<DocenteIDRequest>()).Returns(Task.FromResult(Resumen()));
		var viewModel = new PerfilDocenteViewModel(servicio, new DialogServiceFalso(), new NavegacionFalsa<GestionDocentesViewModel>(),
			new LegajoStore { PersonaID = Guid.NewGuid(), Documento = "30111222" }, new SesionFalsa(), FichaDePrueba.Nueva());

		await viewModel.CargarPerfilCommandAsync.ExecuteAsync(null);

		viewModel.SituacionLaboral.ShouldNotBeNull();
		viewModel.SituacionLaboral.Legajo.ShouldBe("123456");
	}
}
