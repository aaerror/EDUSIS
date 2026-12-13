using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace WPF_Desktop.Shared;

/// <summary>
/// "Visible sólo si habilitado": el elemento se oculta cuando su comando o su bandera lo
/// deshabilitan, en lugar de quedar gris.
/// </summary>
/// <remarks>
/// <para>
/// Es la convención de las pantallas de gestión: una acción que no corresponde al registro elegido
/// no se muestra. Estaba escrita como el mismo binding a <c>IsEnabled</c> de sí mismo en cada botón,
/// más de cincuenta veces y con más de un nombre de conversor; ahora el binding vive acá.
/// </para>
/// <para>
/// Se arma un binding y no un manejador de <c>IsEnabledChanged</c>: así el estado inicial sale bien
/// sin depender del orden en que WPF evalúa el comando y la propiedad.
/// </para>
/// </remarks>
public static class Habilitacion
{
	private static readonly BooleanToVisibilityConverter Visibilidad = new();

	public static readonly DependencyProperty OcultarSiDeshabilitadoProperty =
		DependencyProperty.RegisterAttached(
			"OcultarSiDeshabilitado",
			typeof(bool),
			typeof(Habilitacion),
			new PropertyMetadata(false, AlCambiar));

	public static bool GetOcultarSiDeshabilitado(DependencyObject elemento) =>
		(bool) elemento.GetValue(OcultarSiDeshabilitadoProperty);

	public static void SetOcultarSiDeshabilitado(DependencyObject elemento, bool valor) =>
		elemento.SetValue(OcultarSiDeshabilitadoProperty, valor);

	private static void AlCambiar(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
	{
		if (elemento is not UIElement)
		{
			return;
		}

		if ((bool) e.NewValue)
		{
			BindingOperations.SetBinding(elemento, UIElement.VisibilityProperty, new Binding(nameof(UIElement.IsEnabled))
			{
				RelativeSource = RelativeSource.Self,
				Converter = Visibilidad
			});
		}
		else
		{
			BindingOperations.ClearBinding(elemento, UIElement.VisibilityProperty);
		}
	}
}
