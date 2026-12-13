using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.Shared.Seguridad;
using Domain.Usuarios;
using NSubstitute;
using Shouldly;
using System;
using System.Threading.Tasks;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using WPF_Desktop.ViewModels.Docentes.Puestos;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Cabecera común de Perfil, Puestos y Licencias: a quién pertenece la pantalla, el salto entre las
/// tres y la designación en cátedra con el docente ya elegido.
/// </summary>
[Trait("Categoria", "Unidad")]
public class FichaDocenteViewModelTests
{
	private sealed class Contexto
	{
		public Guid DocenteID { get; } = Guid.NewGuid();
		public IServicioDocente Servicio { get; } = Substitute.For<IServicioDocente>();
		public DesignacionStore Designacion { get; } = new();
		public NavegacionFalsa<PerfilDocenteViewModel> Perfil { get; } = new();
		public NavegacionFalsa<GestionPuestosViewModel> Puestos { get; } = new();
		public NavegacionFalsa<GestionLicenciasViewModel> Licencias { get; } = new();
		public NavegacionFalsa<CatedrasSinDocenteViewModel> CatedrasSinDocente { get; } = new();
		public FichaDocenteViewModel ViewModel { get; }

		public Contexto(bool activo = true, ISesionActual? sesion = null)
		{
			Servicio.MostrarLegajoDocenteAsync(Arg.Any<DocenteIDRequest>())
					.Returns(Task.FromResult(new LegajoDocenteResponse(DocenteID, "Luna, Ana", "30111222", "27301112224", "100200", DateTime.Today.AddYears(-3), activo ? null : DateTime.Today, activo)));

			ViewModel = new FichaDocenteViewModel(Servicio, new DialogServiceFalso(), new LegajoStore { PersonaID = DocenteID },
												  Designacion, sesion ?? new SesionFalsa(), Perfil, Puestos, Licencias, CatedrasSinDocente);
		}
	}

	[Fact]
	public async Task Cargar_muestra_el_nombre_y_el_legajo_del_docente()
	{
		var contexto = new Contexto();

		await contexto.ViewModel.CargarCommandAsync.ExecuteAsync(null);

		contexto.ViewModel.NombreCompleto.ShouldBe("Luna, Ana");
		contexto.ViewModel.Legajo.ShouldBe("100200");
	}

	[Fact]
	public void La_pestana_de_la_pantalla_actual_no_navega_y_las_otras_si()
	{
		var contexto = new Contexto();
		contexto.ViewModel.Seccion = FichaDocenteViewModel.PUESTOS;

		contexto.ViewModel.IrACommand.CanExecute(FichaDocenteViewModel.PUESTOS).ShouldBeFalse();
		contexto.ViewModel.IrACommand.Execute(FichaDocenteViewModel.LICENCIAS);
		contexto.ViewModel.IrACommand.Execute(FichaDocenteViewModel.PERFIL);

		contexto.Licencias.Llamadas.ShouldBe(1);
		contexto.Perfil.Llamadas.ShouldBe(1);
		contexto.Puestos.Llamadas.ShouldBe(0);
	}

	[Fact]
	public async Task Designar_deja_al_docente_en_el_store_antes_de_ir_a_las_catedras()
	{
		var contexto = new Contexto();
		await contexto.ViewModel.CargarCommandAsync.ExecuteAsync(null);
		Guid? enElStoreAlNavegar = null;
		contexto.CatedrasSinDocente.AlNavegar = () => enElStoreAlNavegar = contexto.Designacion.DocenteID;

		contexto.ViewModel.DesignarCommand.Execute(null);

		enElStoreAlNavegar.ShouldBe(contexto.DocenteID);
		contexto.Designacion.NombreCompleto.ShouldBe("Luna, Ana");
		contexto.CatedrasSinDocente.Llamadas.ShouldBe(1);
	}

	[Fact]
	public async Task Sin_GestionarCatedras_o_con_el_docente_desafectado_no_ofrece_designar()
	{
		var sinPermiso = new Contexto(sesion: new SesionFalsa(Permiso.GestionarDocentes));
		var desafectado = new Contexto(activo: false);

		await sinPermiso.ViewModel.CargarCommandAsync.ExecuteAsync(null);
		await desafectado.ViewModel.CargarCommandAsync.ExecuteAsync(null);

		sinPermiso.ViewModel.DesignarCommand.CanExecute(null).ShouldBeFalse();
		desafectado.ViewModel.DesignarCommand.CanExecute(null).ShouldBeFalse();
	}
}
