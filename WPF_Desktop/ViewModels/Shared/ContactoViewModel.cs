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
	private string _telefono;

	// Se fue [EmailAddress]: la expresión regular de abajo es más estricta, así que no agregaba
	// ninguna validación —sólo un segundo mensaje para la misma falla, y en inglés ("The Email
	// field is not a valid e-mail address."), que es lo que ahora se leería debajo del campo.
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe especificar un correo electrónico.")]
	[RegularExpression(@"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$", ErrorMessage = "El formato del correo electrónico es inválido.", MatchTimeoutInMilliseconds = 2500)]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private string _email;


	public ContactoViewModel(ContactoResponse contactoResponse)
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