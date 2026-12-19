using CommunityToolkit.Mvvm.ComponentModel;
using Core.Shared.DTOs.Personas.Responses;
using System.ComponentModel.DataAnnotations;
using WPF_Desktop.Validations;

namespace WPF_Desktop.ViewModels.Shared;

internal partial class ContactoViewModel : ObservableValidator
{
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe especificar un número de teléfono.")]
	// La regla es la de Persona, publicada por Core. Una expresión propia acá aceptaba o rechazaba
	// números distintos de los del dominio.
	[FormatoTelefono]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private string _telefono = string.Empty;

	// También la regla de Persona: la expresión que había acá limitaba el TLD a 2–4 caracteres y no
	// admitía "+" en la parte local. Tampoco [EmailAddress]: su mensaje es en inglés.
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe especificar un correo electrónico.")]
	[FormatoEmail]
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