using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;

namespace WPF_Desktop.Shared;

/// <summary>
/// Fija la cultura con la que WPF formatea los bindings: fechas y números en formato argentino.
/// </summary>
/// <remarks>
/// <para>
/// <strong>WPF no usa la cultura de Windows para los bindings.</strong> Sin <c>ConverterCulture</c>,
/// un binding formatea con el <c>Language</c> del elemento destino, que por defecto es <c>en-US</c>
/// cualquiera sea la configuración de la máquina. Un <c>StringFormat=d</c> mostraba "12/8/2026" por
/// el 8 de diciembre, mientras el <c>DatePicker</c> —que sí lee la cultura del sistema— mostraba la
/// misma fecha como 08/12/2026.
/// </para>
/// <para>
/// <strong>Dos tipos y no uno.</strong> <c>Run</c> y el resto de los <see cref="TextElement"/> no derivan
/// de <see cref="FrameworkElement"/> y tienen su propio valor por defecto, que no hereda del
/// <c>TextBlock</c> que los contiene: la herencia sólo propaga valores asignados, no los por defecto.
/// Se sobrescribe en <see cref="TextElement"/> porque <see cref="FrameworkContentElement"/> ya registra
/// su metadata al sumarse como dueño de la propiedad, y sobrescribirla ahí lanza.
/// </para>
/// <para>
/// <strong>Se aplica antes de crear cualquier elemento.</strong> WPF sella la metadata de un tipo la
/// primera vez que la consulta, y después <c>OverrideMetadata</c> lanza. Por eso la llama el
/// constructor de <c>App</c>, y la suite de presentación en un inicializador de módulo.
/// </para>
/// <para>
/// Es <c>es-AR</c> fijo y no la cultura de Windows, con el mismo criterio que los PDF
/// (<c>PlantillaDocumento</c>): la escuela es argentina aunque la máquina esté en otro idioma.
/// </para>
/// </remarks>
public static class CulturaDeLaAplicacion
{
	public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

	private static readonly object _cerrojo = new();
	private static bool _aplicada;

	/// <summary>Idempotente: la segunda llamada no hace nada.</summary>
	public static void Aplicar()
	{
		lock (_cerrojo)
		{
			if (_aplicada)
			{
				return;
			}

			var idioma = XmlLanguage.GetLanguage(Cultura.IetfLanguageTag);

			FrameworkElement.LanguageProperty.OverrideMetadata(
				typeof(FrameworkElement),
				new FrameworkPropertyMetadata(idioma));

			FrameworkContentElement.LanguageProperty.OverrideMetadata(
				typeof(TextElement),
				new FrameworkPropertyMetadata(idioma));

			_aplicada = true;
		}
	}
}
