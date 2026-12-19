using Shouldly;
using WPF_Desktop.ViewModels.Shared;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// <see cref="ContactoViewModel"/>: el formato del teléfono y del email es regla de <c>Persona</c>, no de la pantalla.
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

	/// <remarks>
	/// Regresión: la expresión regular del ViewModel limitaba el TLD a 2–4 caracteres y no admitía
	/// "+" en la parte local, así que estas direcciones no llegaban nunca a <c>Persona</c>.
	/// </remarks>
	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("nombre+x@escuela.edu.ar")]
	[InlineData("docente@escuela.academy")]
	public void Un_email_que_el_dominio_admite_no_tiene_error_en_la_pantalla(string email)
	{
		var contacto = new ContactoViewModel(null!)
		{
			Telefono = "3815550000",
			Email = email
		};

		contacto.Validar();

		contacto.HasErrors.ShouldBeFalse();
	}

	/// <remarks>Regresión: pasaban al paso 2 del alta y el dominio los rechazaba recién al guardar.</remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Un_correo_y_un_telefono_mal_formados_se_marcan_en_su_campo()
	{
		var contacto = new ContactoViewModel(null!) { Telefono = "abc", Email = "sinarroba" };

		contacto.Validar();

		contacto.GetErrors(nameof(ContactoViewModel.Telefono)).ShouldHaveSingleItem();
		contacto.GetErrors(nameof(ContactoViewModel.Email)).ShouldHaveSingleItem();
	}
}
