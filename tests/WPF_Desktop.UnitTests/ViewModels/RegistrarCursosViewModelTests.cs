using Core.ServicioCursos;
using Domain.Usuarios;
using NSubstitute;
using Shouldly;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Cursos;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Habilitación por permiso del alta de curso.
/// </summary>
/// <remarks>
/// Recorriendo la app como Preceptoría, el botón "Registrar curso" del formulario estaba habilitado:
/// el usuario completaba el alta y recién <c>Core</c> la rechazaba con <c>PermisoDenegadoException</c>.
/// Era el único comando con guarda en <c>Core</c> que no pasaba por la sesión.
/// </remarks>
public class RegistrarCursosViewModelTests
{
	private static RegistrarCursosViewModel Crear(SesionFalsa sesion) =>
		new(Substitute.For<IServicioCurso>(),
			new DialogServiceFalso(),
			new NavegacionFalsa<GestionCursosViewModel>(),
			sesion);

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Sin_GestionarCursos_registrar_nace_gris()
	{
		var viewModel = Crear(new SesionFalsa(Permiso.CargarCalificaciones, Permiso.TomarAsistencia));

		viewModel.RegistrarCommand.CanExecute(null).ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Con_GestionarCursos_registrar_esta_habilitado()
	{
		var viewModel = Crear(new SesionFalsa(Permiso.GestionarCursos));

		viewModel.RegistrarCommand.CanExecute(null).ShouldBeTrue();
	}
}
