using Shouldly;
using WPF_Desktop.ViewModels.Shared;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// <see cref="ContactoViewModel"/>: el formato del teléfono es regla de <c>Persona</c>, no de la pantalla.
/// </summary>
public class ContactoViewModelTests
{
	/// <remarks>
	/// Regresión: el ViewModel tenía su propia expresión regular y rechazaba números que el dominio
	/// acepta, como un celular con el 15 separado (<c>PersonaTests</c> fija que se guarda).
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Un_telefono_que_el_dominio_admite_no_tiene_error_en_la_pantalla()
	{
		var contacto = new ContactoViewModel(null!)
		{
			Telefono = "0351 15 5551234",
			Email = "docente@escuela.edu.ar"
		};

		contacto.Validar();

		contacto.HasErrors.ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Un_telefono_vacio_sigue_marcado_como_requerido()
	{
		var contacto = new ContactoViewModel(null!)
		{
			Telefono = string.Empty,
			Email = "docente@escuela.edu.ar"
		};

		contacto.Validar();

		contacto.GetErrors(nameof(ContactoViewModel.Telefono)).ShouldNotBeEmpty();
	}
}
