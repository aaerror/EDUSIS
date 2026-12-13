using System.Globalization;
using System.Windows.Data;
using System;

namespace WPF_Desktop.Shared.Converters;

/// <summary>Muestra el nombre de un grado ("Primero") como "1° Año". Sólo de ida.</summary>
internal class GradoConverter : IValueConverter
{
	/// <remarks>
	/// Armaba el texto por su cuenta con el valor numérico del enum y además lo devolvía con un
	/// espacio adelante. Ahora lo pide a <see cref="Grados"/>, que lee el texto que el propio
	/// enum declara, para que la pantalla no tenga su tabla de equivalencias.
	/// </remarks>
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
		Grados.Decir(value as string);

	// Se usa para mostrar: el combo de grados elige el NOMBRE por SelectedItem, sin conversor.
	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
		Binding.DoNothing;
}
