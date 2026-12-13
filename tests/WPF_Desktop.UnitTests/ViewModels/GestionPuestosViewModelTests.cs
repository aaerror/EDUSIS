using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using NSubstitute;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Puestos;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Puestos del docente: un comando por acción destructiva y el listado a la vista mientras se edita.
/// </summary>
[Trait("Categoria", "Unidad")]
public class GestionPuestosViewModelTests
{
	private sealed class Contexto
	{
		public Guid DocenteID { get; } = Guid.NewGuid();
		public IServicioDocente Servicio { get; } = Substitute.For<IServicioDocente>();
		public DialogServiceFalso Dialogos { get; } = new();
		public GestionPuestosViewModel ViewModel { get; }

		public Contexto(params PuestoResponse[] puestos)
		{
			Servicio.MostrarLegajoDocenteAsync(Arg.Any<DocenteIDRequest>())
					.Returns(Task.FromResult(new LegajoDocenteResponse(DocenteID, "Luna, Ana", "30111222", "27301112224", "100200", DateTime.Today.AddYears(-3), null, true)));
			Servicio.ListarPuestosDocentesAsync(Arg.Any<DocenteIDRequest>())
					.Returns(Task.FromResult<IReadOnlyCollection<PuestoResponse>>(puestos.ToList()));

			var legajo = new LegajoStore { PersonaID = DocenteID };
			ViewModel = new GestionPuestosViewModel(Servicio, Dialogos, new NavegacionFalsa<GestionDocentesViewModel>(), legajo,
													new SesionFalsa(), FichaDePrueba.Nueva(legajo, Servicio));
		}

		public async Task CargarYElegirAsync(PuestoResponse puesto)
		{
			await ViewModel.CargarPuestosCommandAsync.ExecuteAsync(null);
			ViewModel.PuestoDocente = ViewModel.PuestosDocente.Cast<PuestoDocenteViewModel>().Single(x => x.PuestoID == puesto.PuestoID);
		}
	}

	private static PuestoResponse Puesto(string estado) =>
		new(Guid.NewGuid(), estado, "Profesor", false, DateTime.Today.AddMonths(-1), null, estado == "Activo");

	[Fact]
	public async Task Un_puesto_activo_se_revoca_y_uno_pendiente_se_elimina()
	{
		var activo = Puesto("Activo");
		var contexto = new Contexto(activo);

		await contexto.CargarYElegirAsync(activo);

		contexto.ViewModel.RevocarCommandAsync.CanExecute(null).ShouldBeTrue();
		contexto.ViewModel.EliminarCommandAsync.CanExecute(null).ShouldBeFalse();

		var pendiente = Puesto("Pendiente");
		var otro = new Contexto(pendiente);

		await otro.CargarYElegirAsync(pendiente);

		otro.ViewModel.RevocarCommandAsync.CanExecute(null).ShouldBeFalse();
		otro.ViewModel.EliminarCommandAsync.CanExecute(null).ShouldBeTrue();
	}

	[Fact]
	public async Task Revocar_pide_confirmacion_y_llama_a_Core_con_el_puesto_elegido()
	{
		var activo = Puesto("Activo");
		var contexto = new Contexto(activo);
		await contexto.CargarYElegirAsync(activo);

		await contexto.ViewModel.RevocarCommandAsync.ExecuteAsync(null);

		contexto.Dialogos.Solicitudes.ShouldHaveSingleItem().Titulo.ShouldStartWith("Revocar el puesto");
		await contexto.Servicio.Received(1).RevocarPuestoDocenteAsync(Arg.Is<RevocarPuestoDocenteRequest>(r => r.PuestoID == activo.PuestoID));
		await contexto.Servicio.DidNotReceive().EliminarPuestoDocenteAsync(Arg.Any<EliminarPuestoDocenteRequest>());
	}

	/// <remarks>
	/// Regresión: editar ocultaba el listado y el formulario quedaba sin el contexto de qué puesto se
	/// estaba editando.
	/// </remarks>
	[Fact]
	public async Task Editar_deja_el_listado_a_la_vista_pero_sin_operar()
	{
		var pendiente = Puesto("Pendiente");
		var contexto = new Contexto(pendiente);
		await contexto.CargarYElegirAsync(pendiente);

		contexto.ViewModel.EditarCommandAsync.Execute(null);

		contexto.ViewModel.HayPuestos.ShouldBeTrue();
		contexto.ViewModel.HabilitarListadoPuestos.ShouldBeFalse();
		contexto.ViewModel.HabilitarRegistro.ShouldBeTrue();
		contexto.ViewModel.EliminarCommandAsync.CanExecute(null).ShouldBeFalse();
	}

	[Fact]
	public async Task Cancelar_cierra_el_formulario_y_vuelve_a_habilitar_el_listado()
	{
		var pendiente = Puesto("Pendiente");
		var contexto = new Contexto(pendiente);
		await contexto.CargarYElegirAsync(pendiente);
		contexto.ViewModel.EditarCommandAsync.Execute(null);

		await contexto.ViewModel.CancelarCommandAsync.ExecuteAsync(null);

		contexto.ViewModel.HabilitarRegistro.ShouldBeFalse();
		contexto.ViewModel.HabilitarListadoPuestos.ShouldBeTrue();
	}

	[Fact]
	public async Task Sin_puestos_el_listado_no_se_muestra_y_avisa_como_empezar()
	{
		var contexto = new Contexto();

		await contexto.ViewModel.CargarPuestosCommandAsync.ExecuteAsync(null);

		contexto.ViewModel.HayPuestos.ShouldBeFalse();
		contexto.ViewModel.Mensaje.ShouldContain("Agregar puesto");
	}
}
