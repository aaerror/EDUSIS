using CommunityToolkit.Mvvm.Input;
using Core.ServicioAlumnos;
using Core.ServicioDocentes;
using NSubstitute;
using Shouldly;
using System;
using System.Threading.Tasks;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Alumnos;
using WPF_Desktop.ViewModels.Docentes;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Los perfiles de docente y de alumno abren un bloque de edición por vez.
/// </summary>
/// <remarks>
/// Cancelar recarga el perfil entero desde Core, así que con dos bloques abiertos cancelar uno
/// descartaba lo tipeado en el otro sin avisar. Las dos pantallas son la misma sobre otra
/// entidad: cada prueba corre contra las dos. El perfil docente nombra sus bloques con
/// <see cref="BloqueDelPerfil"/>; el de alumno, todavía con texto.
/// </remarks>
[Trait("Categoria", "Unidad")]
public class PerfilesEdicionPorBloqueTests
{
	private static readonly string[] BLOQUES = { "Sexo", "Contacto", "Domicilio" };

	private static LegajoStore Legajo() => new() { PersonaID = Guid.NewGuid(), Documento = "30111222" };

	/// <summary>El parámetro que cada perfil espera para el bloque nombrado en las pruebas.</summary>
	private sealed record Perfil(IRelayCommand Editar, IAsyncRelayCommand Cancelar, Func<string, object> Bloque);

	private static Perfil Abrir(string pantalla)
	{
		if (pantalla == "Docente")
		{
			var docente = new PerfilDocenteViewModel(Substitute.For<IServicioDocente>(), new DialogServiceFalso(),
													 new NavegacionFalsa<GestionDocentesViewModel>(), Legajo(), new SesionFalsa(),
													 FichaDePrueba.Nueva());
			return new Perfil(docente.EditarCommand, docente.CancelarCommand, BloqueDocente);
		}

		var alumno = new PerfilAlumnoViewModel(Substitute.For<IServicioAlumno>(), new DialogServiceFalso(),
											   new NavegacionFalsa<GestionAlumnosViewModel>(), Legajo());
		return new Perfil(alumno.EditarCommand, alumno.CancelarCommand, bloque => bloque);
	}

	private static object BloqueDocente(string bloque) => bloque switch
	{
		"Sexo" => BloqueDelPerfil.DatosPersonales,
		"Contacto" => BloqueDelPerfil.Contacto,
		"Domicilio" => BloqueDelPerfil.Domicilio,
		_ => throw new ArgumentOutOfRangeException(nameof(bloque), bloque, "Bloque sin equivalente en el perfil docente.")
	};

	/// <remarks>
	/// Regresión: los guardados del perfil exigen GestionarDocentes en Core, pero el botón Editar se
	/// habilitaba igual y el rechazo llegaba recién al guardar.
	/// </remarks>
	[Theory]
	[InlineData("Sexo")]
	[InlineData("Contacto")]
	[InlineData("Domicilio")]
	public void Sin_GestionarDocentes_el_perfil_docente_no_abre_ningun_bloque(string bloque)
	{
		var docente = new PerfilDocenteViewModel(Substitute.For<IServicioDocente>(), new DialogServiceFalso(),
												 new NavegacionFalsa<GestionDocentesViewModel>(), Legajo(),
												 new SesionFalsa(Domain.Usuarios.Permiso.ResolverLicencias), FichaDePrueba.Nueva());

		docente.EditarCommand.CanExecute(BloqueDocente(bloque)).ShouldBeFalse();
	}

	public static TheoryData<string, string> PantallasYBloques()
	{
		var datos = new TheoryData<string, string>();
		foreach (var pantalla in new[] { "Docente", "Alumno" })
		{
			foreach (var bloque in BLOQUES)
			{
				datos.Add(pantalla, bloque);
			}
		}
		return datos;
	}

	[Theory]
	[MemberData(nameof(PantallasYBloques))]
	public void Con_un_bloque_abierto_no_se_puede_abrir_ningun_otro(string pantalla, string abierto)
	{
		var perfil = Abrir(pantalla);

		perfil.Editar.Execute(perfil.Bloque(abierto));

		foreach (var bloque in BLOQUES)
		{
			perfil.Editar.CanExecute(perfil.Bloque(bloque)).ShouldBeFalse($"{pantalla}: con {abierto} abierto, {bloque} no debería poder abrirse");
		}
	}

	[Theory]
	[MemberData(nameof(PantallasYBloques))]
	public async Task Cancelar_el_bloque_abierto_vuelve_a_habilitar_los_tres(string pantalla, string abierto)
	{
		var perfil = Abrir(pantalla);
		perfil.Editar.Execute(perfil.Bloque(abierto));

		await perfil.Cancelar.ExecuteAsync(perfil.Bloque(abierto));

		foreach (var bloque in BLOQUES)
		{
			perfil.Editar.CanExecute(perfil.Bloque(bloque)).ShouldBeTrue($"{pantalla}: tras cancelar {abierto}, {bloque} debería poder abrirse");
		}
	}

	/// <remarks>
	/// En el perfil docente el bloque es un enum y la vista lo pasa con x:Static, así que un nombre
	/// inexistente ya no compila; queda la prueba del alumno, que sigue con texto.
	/// </remarks>
	[Fact]
	public void Un_bloque_inexistente_no_se_ofrece()
	{
		Abrir("Alumno").Editar.CanExecute("Usuario").ShouldBeFalse();
	}

	/// <summary>Abrir un bloque del perfil docente lo marca como el que se edita, y sólo a él.</summary>
	[Fact]
	public void Abrir_un_bloque_del_perfil_docente_habilita_solo_sus_campos()
	{
		var docente = new PerfilDocenteViewModel(Substitute.For<IServicioDocente>(), new DialogServiceFalso(),
												 new NavegacionFalsa<GestionDocentesViewModel>(), Legajo(), new SesionFalsa(),
												 FichaDePrueba.Nueva());

		docente.EditarCommand.Execute(BloqueDelPerfil.Contacto);

		docente.BloqueAbierto.ShouldBe(BloqueDelPerfil.Contacto);
		docente.EditandoContacto.ShouldBeTrue();
		docente.EditandoDatosPersonales.ShouldBeFalse();
		docente.GuardarCommand.CanExecute(BloqueDelPerfil.Contacto).ShouldBeTrue();
		docente.GuardarCommand.CanExecute(BloqueDelPerfil.Domicilio).ShouldBeFalse();
	}
}
