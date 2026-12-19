using Core.Shared.Personas;
using System.ComponentModel.DataAnnotations;

namespace WPF_Desktop.Validations;

/// <summary>
/// Teléfono con el formato que admite el dominio. Un valor vacío no es su error: lo marca <c>[Required]</c>.
/// </summary>
internal class FormatoTelefono : ValidationAttribute
{
	public override string FormatErrorMessage(string name) =>
		"El teléfono no tiene un formato válido: va con código de área, por ejemplo 11 5555 5555.";

	public override bool IsValid(object? value) =>
		value is not string texto || string.IsNullOrWhiteSpace(texto) || FormatosDeContacto.EsTelefonoValido(texto);
}
