using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace WPF_Desktop.Shared;

/// <summary>
/// Da a cada control de formulario el nombre accesible de su rótulo, y a cada botón el de su texto.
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

	#region Rótulo suelto
	/// <summary>
	/// Para el <c>Label</c> que está fuera de un <c>Campo</c>: nombra al control de su <c>Target</c>.
	/// </summary>
	public static readonly DependencyProperty RotularDestinoProperty =
		DependencyProperty.RegisterAttached(
			"RotularDestino",
			typeof(bool),
			typeof(Accesibilidad),
			new PropertyMetadata(false, AlCambiarRotularDestino));

	public static bool GetRotularDestino(DependencyObject elemento) =>
		(bool) elemento.GetValue(RotularDestinoProperty);

	public static void SetRotularDestino(DependencyObject elemento, bool valor) =>
		elemento.SetValue(RotularDestinoProperty, valor);

	private static void AlCambiarRotularDestino(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
	{
		if (elemento is not Label rotulo)
		{
			return;
		}

		rotulo.Loaded -= AlCargarseElRotulo;

		if ((bool) e.NewValue)
		{
			rotulo.Loaded += AlCargarseElRotulo;
		}
	}

	private static void AlCargarseElRotulo(object sender, RoutedEventArgs e)
	{
		var rotulo = (Label) sender;

		if (rotulo.Target is { } control
			&& rotulo.Content is string texto
			&& !string.IsNullOrWhiteSpace(texto)
			&& string.IsNullOrEmpty(AutomationProperties.GetName(control)))
		{
			AutomationProperties.SetName(control, texto);
		}
	}
	#endregion

	#region Botón
	/// <summary>
	/// Nombra al botón cuyo contenido no es una cadena. WPF sólo toma como nombre el texto directo:
	/// un botón con ícono y texto dentro de un panel se anunciaba como "botón", sin decir de qué.
	/// </summary>
	public static readonly DependencyProperty NombrarBotonProperty =
		DependencyProperty.RegisterAttached(
			"NombrarBoton",
			typeof(bool),
			typeof(Accesibilidad),
			new PropertyMetadata(false, AlCambiarNombrarBoton));

	public static bool GetNombrarBoton(DependencyObject elemento) =>
		(bool) elemento.GetValue(NombrarBotonProperty);

	public static void SetNombrarBoton(DependencyObject elemento, bool valor) =>
		elemento.SetValue(NombrarBotonProperty, valor);

	private static void AlCambiarNombrarBoton(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
	{
		if (elemento is not Button boton)
		{
			return;
		}

		boton.Loaded -= AlCargarseElBoton;

		if ((bool) e.NewValue)
		{
			boton.Loaded += AlCargarseElBoton;
		}
	}

	private static void AlCargarseElBoton(object sender, RoutedEventArgs e)
	{
		var boton = (Button) sender;

		if (boton.Content is string contenido && !contenido.All(EsGlifo) || !string.IsNullOrEmpty(AutomationProperties.GetName(boton)))
		{
			return;
		}

		// Manda el texto visible, que es el que dice quien maneja la aplicación por voz. Un botón de
		// sólo ícono toma su ayuda. Se enlaza en lugar de copiarse: "Maximizar" pasa a "Restaurar".
		var texto = (boton.Content as Panel)?.Children.OfType<TextBlock>()
											  // El ícono también es un TextBlock: su "texto" es un glifo.
											  .FirstOrDefault(x => x.GetType() == typeof(TextBlock));

		var enlace = texto is null
			? new Binding(nameof(Button.ToolTip)) { Source = boton, Mode = BindingMode.OneWay }
			: new Binding(nameof(TextBlock.Text)) { Source = texto, Mode = BindingMode.OneWay };

		BindingOperations.SetBinding(boton, AutomationProperties.NameProperty, enlace);
	}

	// Las fuentes de íconos usan el área de uso privado de Unicode: un lector no tiene qué leer ahí.
	private static bool EsGlifo(char caracter) =>
		char.GetUnicodeCategory(caracter) == System.Globalization.UnicodeCategory.PrivateUse;
	#endregion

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
