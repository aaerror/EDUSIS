using Core.Shared.Personas;
using System.ComponentModel.DataAnnotations;

namespace WPF_Desktop.Validations;

/// <summary>
/// Correo con el formato que admite el dominio. Un valor vacío no es su error: lo marca <c>[Required]</c>.
/// </summary>
internal class FormatoEmail : ValidationAttribute
{
	public override string FormatErrorMessage(string name) =>
		"El correo no tiene un formato válido. Ejemplo: nombre@edu.ar.";

	public override bool IsValid(object? value) =>
		value is not string texto || string.IsNullOrWhiteSpace(texto) || FormatosDeContacto.EsEmailValido(texto);
}
