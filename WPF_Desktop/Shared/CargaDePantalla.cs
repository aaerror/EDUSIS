using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace WPF_Desktop.Shared;

/// <summary>
/// Ejecuta el comando de carga de una pantalla cuando la pantalla se abre: al cargarse la vista y
/// también cuando WPF la reutiliza para un ViewModel nuevo del mismo tipo.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Por qué no alcanza con un <c>EventTrigger</c> sobre <c>Loaded</c>.</strong> El área de
/// contenido de <c>MainWindow</c> dibuja el ViewModel activo con un <c>DataTemplate</c> implícito por
/// tipo. Si el ViewModel entrante es del mismo tipo que el saliente —elegir en el menú la pantalla que
/// ya está abierta—, el template no cambia y el <c>ContentPresenter</c> conserva la vista: sólo le
/// cambia el <c>DataContext</c>. <c>Loaded</c> no vuelve a dispararse, la carga del ViewModel nuevo
/// nunca corre y la pantalla queda en su estado vacío ("Sin docentes activos").
/// </para>
/// <para>
/// <strong>Sólo cuenta el cambio de un ViewModel a otro.</strong> Cuando entra una pantalla de OTRO
/// tipo, la vista saliente pasa a <c>DataContext = null</c> antes de que la retire la siguiente pasada
/// de layout, y la entrante carga en su propio <c>Loaded</c>. Un cambio entre dos valores no nulos con
/// la vista cargada sólo ocurre cuando WPF la reutiliza. Si la vista saliente recibiera el ViewModel
/// entrante, con nombres de comando compartidos (<c>CargarCommandAsync</c>) dispararía una segunda
/// carga sobre el mismo <c>DbContext</c>: lo fija <c>CargaDePantallaTests</c>.
/// </para>
/// <para>
/// <strong>Por qué se posterga.</strong> El evento <c>DataContextChanged</c> no garantiza que el
/// binding de <see cref="ComandoProperty"/> ya apunte al comando del ViewModel nuevo. Encolar con
/// prioridad <see cref="DispatcherPriority.Loaded"/> deja correr antes la actualización de bindings
/// (<see cref="DispatcherPriority.DataBind"/>).
/// </para>
/// </remarks>
public static class CargaDePantalla
{
	/// <summary>El comando que carga los datos de la pantalla.</summary>
	public static readonly DependencyProperty ComandoProperty =
		DependencyProperty.RegisterAttached(
			"Comando",
			typeof(ICommand),
			typeof(CargaDePantalla),
			new PropertyMetadata(null, AlCambiarComando));

	/// <summary>
	/// Marca que el elemento ya está suscripto. Sin ella, un comando que pasa por <see langword="null"/>
	/// —la vista saliente pierde su <c>DataContext</c>— y vuelve a tener valor suscribiría dos veces.
	/// </summary>
	private static readonly DependencyProperty SuscriptoProperty =
		DependencyProperty.RegisterAttached(
			"Suscripto",
			typeof(bool),
			typeof(CargaDePantalla),
			new PropertyMetadata(false));

	public static ICommand? GetComando(DependencyObject elemento) => (ICommand?) elemento.GetValue(ComandoProperty);

	public static void SetComando(DependencyObject elemento, ICommand? valor) => elemento.SetValue(ComandoProperty, valor);

	private static void AlCambiarComando(DependencyObject elemento, DependencyPropertyChangedEventArgs e)
	{
		if (elemento is not FrameworkElement vista || (bool) vista.GetValue(SuscriptoProperty))
		{
			return;
		}

		vista.SetValue(SuscriptoProperty, true);
		vista.Loaded += AlCargarse;
		vista.DataContextChanged += AlCambiarDataContext;

		// Una vista puesta directo en la ventana, y no por template, puede cargarse sin DataContext y
		// recibir el ViewModel después (la credencial de sesión de MainWindow): el comando llega con la
		// vista ya cargada, su Loaded no se repite y la suscripción de arriba nunca correría. Una vista
		// de template recibe el comando antes de cargarse y sigue entrando por AlCargarse.
		if (vista.IsLoaded)
		{
			Ejecutar(vista);
		}
	}

	private static void AlCargarse(object sender, RoutedEventArgs e) =>
		Ejecutar((FrameworkElement) sender);

	private static void AlCambiarDataContext(object sender, DependencyPropertyChangedEventArgs e)
	{
		var vista = (FrameworkElement) sender;

		// Antes de Loaded no hay nada que hacer: la primera carga la dispara AlCargarse. Un null de
		// cualquier lado es la vista saliente soltando su ViewModel, no una pantalla nueva.
		if (!vista.IsLoaded || e.OldValue is null || e.NewValue is null)
		{
			return;
		}

		var entrante = e.NewValue;

		vista.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
		{
			// Si mientras tanto entró otra pantalla, la carga ya no es de este ViewModel.
			if (vista.IsLoaded && ReferenceEquals(vista.DataContext, entrante))
			{
				Ejecutar(vista);
			}
		});
	}

	/// <summary>Mismo criterio que <c>InvokeCommandAction</c>: respeta el <c>CanExecute</c>.</summary>
	private static void Ejecutar(FrameworkElement vista)
	{
		var comando = GetComando(vista);

		if (comando?.CanExecute(null) == true)
		{
			comando.Execute(null);
		}
	}
}
