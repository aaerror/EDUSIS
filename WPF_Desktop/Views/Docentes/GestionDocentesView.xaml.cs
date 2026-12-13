using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WPF_Desktop.Views.Docentes;

public partial class GestionDocentesView : UserControl
{
	public GestionDocentesView()
	{
		InitializeComponent();
	}

	/// <summary>
	/// El foco arranca en el filtro: se llega al índice a buscar a alguien. Se posterga al
	/// despachador porque durante Loaded la vista entrante todavía no es la que tiene el teclado.
	/// </summary>
	private void AlCargar(object sender, RoutedEventArgs e) =>
		Dispatcher.BeginInvoke(DispatcherPriority.Input, () => CampoTermino.Focus());
}
