using Core.ServicioDocentes;
using Core.Shared.Seguridad;
using NSubstitute;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using WPF_Desktop.ViewModels.Docentes.Puestos;

namespace WPF_Desktop.UnitTests.Dobles;

/// <summary>
/// La cabecera común de Perfil, Puestos y Licencias para las pruebas de esas pantallas, que no la
/// miran: servicio sustituto y navegaciones falsas.
/// </summary>
internal static class FichaDePrueba
{
	public static FichaDocenteViewModel Nueva(LegajoStore? legajo = null,
											  IServicioDocente? servicio = null,
											  ISesionActual? sesion = null,
											  DesignacionStore? designacion = null) =>
		new(servicio ?? Substitute.For<IServicioDocente>(),
			new DialogServiceFalso(),
			legajo ?? new LegajoStore(),
			designacion ?? new DesignacionStore(),
			sesion ?? new SesionFalsa(),
			new NavegacionFalsa<PerfilDocenteViewModel>(),
			new NavegacionFalsa<GestionPuestosViewModel>(),
			new NavegacionFalsa<GestionLicenciasViewModel>(),
			new NavegacionFalsa<CatedrasSinDocenteViewModel>());
}
