using CommunityToolkit.Mvvm.ComponentModel;
using Core.Shared.DTOs.Personas.Responses;
using System.ComponentModel.DataAnnotations;

namespace WPF_Desktop.ViewModels.Shared;

internal partial class ContactoViewModel : ObservableValidator
{
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe especificar un número de telefono.")]
	// Sin expresión regular: el formato lo valida Persona al guardar (FormatoTelefonoInvalidoException),
	// después de normalizar espacios, guiones y puntos. La que había acá era otro patrón y aceptaba o
	// rechazaba números distintos de los del dominio.
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private string _telefono = string.Empty;

	// Sin expresión regular: el formato lo valida Persona al guardar (FormatoEmailInvalidoException).
	// La que había acá limitaba el TLD a 2–4 caracteres y no admitía "+" en la parte local, así que
	// rechazaba direcciones que el dominio acepta. Tampoco [EmailAddress]: su mensaje es en inglés.
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe especificar un correo electrónico.")]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private string _email = string.Empty;


	public ContactoViewModel(ContactoResponse? contactoResponse)
	{
		if (contactoResponse is not null)
		{
			Telefono = contactoResponse.Telefono;
			Email = contactoResponse.Email;
		}
	}

	/// <inheritdoc cref="InformacionPersonalViewModel.Validar"/>
	public void Validar() =>
		ValidateAllProperties();
}