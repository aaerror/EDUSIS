using Domain.Personas;

namespace Core.Shared.Personas;

/// <summary>
/// Formato del correo y del teléfono, para que los formularios marquen el campo antes de guardar.
/// </summary>
/// <remarks>
/// La regla es la de <see cref="Persona"/>, no una copia: la presentación no referencia
/// <c>Domain</c>, y sus expresiones propias rechazaban valores que el dominio admite.
/// </remarks>
public static class FormatosDeContacto
{
	public static bool EsEmailValido(string email) =>
		Persona.EsEmailValido(email);

	public static bool EsTelefonoValido(string telefono) =>
		Persona.EsTelefonoValido(telefono);
}
