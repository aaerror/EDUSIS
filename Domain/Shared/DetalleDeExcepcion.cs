namespace Domain.Shared;

/// <summary>
/// Separa lo que lee el usuario de lo que lee quien diagnostica. La UI muestra <c>ex.Message</c> tal
/// cual, así que un parámetro técnico (un <c>nameof</c> como <c>request.DocenteID</c>, un Guid) no va
/// en el mensaje: viaja en <see cref="Exception.Data"/> y sólo aparece en el log. Un dato de negocio
/// (el legajo o el CUIL ingresados, el motivo de la regla) sí va, compuesto con <see cref="Componer"/>.
/// </summary>
public static class DetalleDeExcepcion
{
	public const string CLAVE_PARAMETRO = "Parametro";


	/// <summary>
	/// "Texto de la regla. Etiqueta: valor", sin punto doble cuando el texto ya termina en punto, y sin
	/// sufijo cuando el valor está vacío (no queda "Etiqueta: " colgando).
	/// </summary>
	public static string Componer(string mensaje, string etiqueta, string? valor)
	{
		var texto = mensaje.TrimEnd();

		if (string.IsNullOrWhiteSpace(valor))
			return texto;

		var cierre = texto.EndsWith('.') ? string.Empty : ".";
		return $"{texto}{cierre} {etiqueta}: {valor}";
	}

	/// <summary>
	/// Adjunta el parámetro técnico sin tocar el mensaje. Un parámetro vacío no se guarda.
	/// </summary>
	public static void AdjuntarParametro(this Exception excepcion, string? parametro)
	{
		if (!string.IsNullOrWhiteSpace(parametro))
			excepcion.Data[CLAVE_PARAMETRO] = parametro;
	}

	/// <summary>
	/// Mensaje para el log: el que lee el usuario más el parámetro técnico, si lo hay.
	/// </summary>
	public static string DetalleTecnico(this Exception excepcion)
	{
		return Componer(excepcion.Message, "Parámetro", excepcion.Data[CLAVE_PARAMETRO] as string);
	}
}
