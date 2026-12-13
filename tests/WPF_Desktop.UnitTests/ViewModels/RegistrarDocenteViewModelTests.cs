using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using NSubstitute;
using Shouldly;
using System;
using System.Threading.Tasks;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Docentes;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Alta de docente en dos pasos: cancelar en cualquiera, resumen de lo que falta y salto a la ficha
/// del registrado.
/// </summary>
[Trait("Categoria", "Unidad")]
public class RegistrarDocenteViewModelTests
{
	private sealed class Contexto
	{
		public IServicioDocente Servicio { get; } = Substitute.For<IServicioDocente>();
		public DialogServiceFalso Dialogos { get; } = new();
		public LegajoStore Legajo { get; } = new();
		public NavegacionFalsa<GestionDocentesViewModel> Indice { get; } = new();
		public NavegacionFalsa<PerfilDocenteViewModel> Perfil { get; } = new();
		public RegistrarDocenteViewModel ViewModel { get; }

		public Contexto() =>
			ViewModel = new RegistrarDocenteViewModel(Servicio, Dialogos, Indice, new SesionFalsa(), Perfil, Legajo);

		public void CompletarSegundoPaso()
		{
			ViewModel.InformacionPersonal.DocumentoNacionalIdentidad = "30111222";
			ViewModel.LegajoDocente.Legajo = "123456";
			ViewModel.LegajoDocente.PrefijoCuil = "27";
			ViewModel.LegajoDocente.DocumentoNacionalIdentidad = "30111222";
			ViewModel.LegajoDocente.PosfijoCuil = "4";
			ViewModel.PuestoDocente.Posicion = "Profesor";
		}
	}

	[Fact]
	public void Continuar_con_el_paso_incompleto_dice_cuantos_datos_faltan_y_no_avanza()
	{
		var contexto = new Contexto();

		contexto.ViewModel.ContinuarCommand.Execute(null);

		contexto.ViewModel.Tab.ShouldBe(0);
		contexto.ViewModel.ErroresDelPaso.ShouldStartWith("Hay ");
		contexto.ViewModel.ErroresDelPaso.ShouldContain("datos por corregir");
	}

	[Fact]
	public void Cancelar_sin_nada_cargado_vuelve_al_indice_sin_preguntar()
	{
		var contexto = new Contexto();

		contexto.ViewModel.CancelarCommand.Execute(null);

		contexto.Dialogos.Confirmaciones.ShouldBeEmpty();
		contexto.Indice.Llamadas.ShouldBe(1);
	}

	[Fact]
	public void Cancelar_con_datos_pregunta_y_si_no_se_confirma_se_queda()
	{
		var contexto = new Contexto();
		contexto.ViewModel.InformacionPersonal.Apellido = "Luna";
		contexto.Dialogos.RespuestaDeConfirmacion = false;

		contexto.ViewModel.CancelarCommand.Execute(null);

		contexto.Dialogos.Confirmaciones.ShouldHaveSingleItem();
		contexto.Indice.Llamadas.ShouldBe(0);
	}

	[Fact]
	public async Task Registrar_deja_al_docente_en_el_store_y_abre_su_ficha()
	{
		var contexto = new Contexto();
		var docenteID = Guid.NewGuid();
		contexto.Servicio.RegistrarDocenteAsync(Arg.Any<RegistrarDocenteRequest>()).Returns(Task.FromResult(docenteID));
		contexto.CompletarSegundoPaso();
		Guid? enElStoreAlNavegar = null;
		contexto.Perfil.AlNavegar = () => enElStoreAlNavegar = contexto.Legajo.PersonaID;

		await contexto.ViewModel.GuardarCommand.ExecuteAsync(null);

		contexto.Dialogos.Errores.ShouldBeEmpty();
		enElStoreAlNavegar.ShouldBe(docenteID);
		contexto.Perfil.Llamadas.ShouldBe(1);
		contexto.Dialogos.Informaciones.ShouldHaveSingleItem().Titulo.ShouldBe("Docente registrado");
	}

	[Fact]
	public async Task Si_Core_rechaza_el_alta_muestra_el_motivo_y_no_navega()
	{
		var contexto = new Contexto();
		contexto.Servicio.RegistrarDocenteAsync(Arg.Any<RegistrarDocenteRequest>())
						 .Returns(Task.FromException<Guid>(new InvalidOperationException("El legajo ya existe.")));
		contexto.CompletarSegundoPaso();

		await contexto.ViewModel.GuardarCommand.ExecuteAsync(null);

		contexto.Dialogos.Errores.ShouldHaveSingleItem().Mensaje.ShouldBe("El legajo ya existe.");
		contexto.Perfil.Llamadas.ShouldBe(0);
	}
}
