using System.Globalization;

namespace Domain.Shared;

/// <summary>
/// Los dos formatos con que el sistema escribe una fecha: corto ("10/12/2026") y largo
/// ("jueves, 10 de diciembre de 2026"). Única definición para las cuatro capas: mensajes de
/// excepción, respuestas de <c>Core</c>, documentos PDF y pantallas.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Siempre con <see cref="Cultura"/>, nunca con la de la máquina.</strong> Sin cultura
/// explícita, <c>ToString("d")</c> o <c>"D"</c> salen en el idioma de Windows ("Thursday, December
/// 10, 2026" en una máquina en inglés), y hasta <c>"dd/MM/yyyy"</c> cambia: la barra es el separador
/// de fecha de la cultura, no un literal.
/// </para>
/// <para>
/// Vive en <c>Domain</c> porque es la única capa que ven todas, y el dominio ya escribe fechas en sus
/// mensajes. Las vistas usan los patrones en sus <c>StringFormat</c> con <c>x:Static</c>; ahí la
/// cultura la pone el <c>Language</c> que fija la aplicación al arrancar.
/// </para>
/// </remarks>
public static class Fechas
{
	/// <summary>"10/12/2026".</summary>
	public const string PATRON_CORTO = "dd/MM/yyyy";

	/// <summary>"jueves, 10 de diciembre de 2026".</summary>
	public const string PATRON_LARGO = "dddd, d 'de' MMMM 'de' yyyy";

	public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

	/// <summary>"10/12/2026".</summary>
	public static string EnFormatoCorto(this DateTime fecha) =>
		fecha.ToString(PATRON_CORTO, Cultura);

	/// <summary>"jueves, 10 de diciembre de 2026".</summary>
	public static string EnFormatoLargo(this DateTime fecha) =>
		fecha.ToString(PATRON_LARGO, Cultura);
}
