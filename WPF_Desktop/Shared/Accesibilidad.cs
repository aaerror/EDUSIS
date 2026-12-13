using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace WPF_Desktop.Shared;

/// <summary>
/// Da a cada control de formulario el nombre accesible de su rótulo.
/// </summary>
/// <remarks>
/// <para>
/// En la plantilla <c>Campo</c> el rótulo es un <c>Label</c> hermano del control, y UI Automation no
/// los relaciona: los lectores de pantalla anunciaban "cuadro de edición" sin decir de qué campo.
/// <c>Label.Target</c> mueve el foco con la tecla de acceso, pero no nombra al control.
/// </para>
/// <para>
/// Se aplica al cargarse porque el contenido de un <c>HeaderedContentControl</c> escrito en XAML
/// llega después que su estilo. Un <c>AutomationProperties.Name</c> puesto a mano en la vista gana:
/// sólo se completa el que falta.
/// </para>
/// </remarks>
public static class Accesibilidad
{
	public static readonly DependencyProperty RotularContenidoProperty =
		DependencyProperty.RegisterAttached(
			"RotularContenido",
			typeof(bool),
			typeof(Accesibilidad),
			new PropertyMetadata(false, AlCambiar));

	public static bool GetRotularContenido(DependencyObject elemento) =>
		(bool) elemento.GetValue(RotularContenidoProperty);

	public static void SetRotularContenido(DependencyObject elemento, bool valor) =>
		elemento.SetValue(RotularContenidoProperty, valor);

	private static void AlCambiar(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
	{
		if (elemento is not HeaderedContentControl campo)
		{
			return;
		}

		campo.Loaded -= AlCargarse;

		if ((bool) e.NewValue)
		{
			campo.Loaded += AlCargarse;
			Rotular(campo);
		}
	}

	private static void AlCargarse(object sender, RoutedEventArgs e) =>
		Rotular((HeaderedContentControl) sender);

	private static void Rotular(HeaderedContentControl campo)
	{
		if (campo.Content is DependencyObject control
			&& campo.Header is string rotulo
			&& !string.IsNullOrWhiteSpace(rotulo)
			&& string.IsNullOrEmpty(AutomationProperties.GetName(control)))
		{
			AutomationProperties.SetName(control, rotulo);
		}
	}
}
