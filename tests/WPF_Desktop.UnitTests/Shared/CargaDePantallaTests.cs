using CommunityToolkit.Mvvm.Input;
using Shouldly;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using WPF_Desktop.Shared;
using Xunit;

namespace WPF_Desktop.UnitTests.Shared;

/// <summary>
/// <see cref="CargaDePantalla"/> sobre el mismo mecanismo que usa <c>MainWindow</c>: un
/// <see cref="ContentControl"/> que dibuja el ViewModel activo con un <see cref="DataTemplate"/>
/// implícito por tipo, dentro de una ventana real.
/// </summary>
/// <remarks>
/// <para>
/// Hace falta una ventana mostrada: <c>Loaded</c> sólo se dispara con la vista conectada a una
/// <see cref="PresentationSource"/>, y medir y acomodar no alcanza. La ventana se abre fuera de la
/// pantalla y sin activarse.
/// </para>
/// <para>
/// Entra en <see cref="ColeccionDeWPF"/> porque comparte el AppDomain con las clases que levantan la
/// <c>Application</c>.
/// </para>
/// </remarks>
[Collection(ColeccionDeWPF.NOMBRE)]
public class CargaDePantallaTests
{
	#region Al abrir
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Al_abrir_la_pantalla_carga_una_sola_vez() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var pantalla = new PantallaA();

			escenario.Mostrar(pantalla);

			pantalla.Cargas.ShouldBe(1);
		});
	#endregion

	#region Reabrir la pantalla del mismo tipo
	/// <summary>
	/// El caso del defecto: el menú reabre la pantalla abierta, WPF conserva la vista y
	/// <c>Loaded</c> no se repite. El ViewModel nuevo tiene que cargar igual.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Reabrir_la_misma_pantalla_carga_el_ViewModel_nuevo() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var saliente = new PantallaA();
			var entrante = new PantallaA();

			escenario.Mostrar(saliente);
			var vistaSaliente = escenario.VistaActual;

			escenario.Mostrar(entrante);

			// Precondición: si WPF no reutilizara la vista, esta prueba no reproduciría el defecto.
			escenario.VistaActual.ShouldBeSameAs(vistaSaliente);
			entrante.Cargas.ShouldBe(1);
			saliente.Cargas.ShouldBe(1);
		});
	#endregion

	#region Pasar a otra pantalla
	/// <summary>
	/// La entrante carga en su <c>Loaded</c> y nada más: el cambio de la vista saliente (que suelta su
	/// ViewModel) no dispara otra carga, aunque las dos pantallas llamen igual a su comando.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Pasar_a_una_pantalla_de_otro_tipo_carga_la_entrante_una_sola_vez() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var saliente = new PantallaA();
			var entrante = new PantallaB();

			escenario.Mostrar(saliente);
			escenario.Mostrar(entrante);

			entrante.Cargas.ShouldBe(1);
			saliente.Cargas.ShouldBe(1);
		});

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Volver_a_una_pantalla_de_otro_tipo_la_carga_de_nuevo() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var primera = new PantallaA();
			var intermedia = new PantallaB();
			var vuelta = new PantallaA();

			escenario.Mostrar(primera);
			escenario.Mostrar(intermedia);
			escenario.Mostrar(vuelta);

			vuelta.Cargas.ShouldBe(1);
			intermedia.Cargas.ShouldBe(1);
			primera.Cargas.ShouldBe(1);
		});
	#endregion

	/// <summary>
	/// La premisa de que <see cref="CargaDePantalla"/> ignore los cambios hacia <c>null</c>: la vista
	/// saliente suelta su ViewModel y nunca recibe el entrante. Si una versión de WPF cambiara esto,
	/// la vista saliente cargaría la pantalla entrante por segunda vez.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void La_vista_saliente_suelta_su_ViewModel_sin_recibir_el_entrante() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			escenario.Mostrar(new PantallaA());
			var vistaSaliente = (FrameworkElement) escenario.VistaActual!;
			var recibidos = new List<object?>();
			vistaSaliente.DataContextChanged += (_, e) => recibidos.Add(e.NewValue);

			escenario.Mostrar(new PantallaB());

			recibidos.ShouldBe(new object?[] { null });
		});

	#region Vista puesta directo, sin template
	/// <summary>
	/// El caso de la credencial de sesión (<c>UsuarioView</c> en <c>MainWindow</c>): la vista no sale
	/// de un template sino que está puesta directo, se carga sin <c>DataContext</c> y el ViewModel
	/// llega después, en el <c>Loaded</c> de la ventana. El comando aparece con la vista ya cargada,
	/// así que su <c>Loaded</c> no vuelve a dispararse y la carga tiene que correr igual.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Una_vista_cargada_que_recibe_su_ViewModel_despues_lo_carga_una_vez() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var vista = escenario.MostrarVistaSinDataContext();
			var pantalla = new PantallaA();

			vista.IsLoaded.ShouldBeTrue();
			escenario.Asignar(vista, pantalla);

			pantalla.Cargas.ShouldBe(1);
		});

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Una_vista_cargada_sin_ViewModel_no_carga_nada() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var vista = escenario.MostrarVistaSinDataContext();

			CargaDePantalla.GetComando(vista).ShouldBeNull();
		});
	#endregion

	#region CanExecute
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void No_carga_si_el_comando_no_puede_ejecutarse() =>
		EjecutarEnSTA(() =>
		{
			using var escenario = new Escenario();
			var pantalla = new PantallaA(habilitada: false);

			escenario.Mostrar(pantalla);

			pantalla.Cargas.ShouldBe(0);
		});
	#endregion

	#region Infraestructura
	/// <summary>
	/// Dos ViewModels de tipos distintos con el comando de carga con el MISMO nombre, como
	/// <c>CargarCommandAsync</c> en varias pantallas reales.
	/// </summary>
	private abstract class Pantalla
	{
		protected Pantalla(bool habilitada) =>
			CargarCommand = new RelayCommand(() => Cargas++, () => habilitada);

		public int Cargas { get; private set; }

		public RelayCommand CargarCommand { get; }
	}

	private sealed class PantallaA : Pantalla
	{
		public PantallaA(bool habilitada = true) : base(habilitada) { }
	}

	private sealed class PantallaB : Pantalla
	{
		public PantallaB(bool habilitada = true) : base(habilitada) { }
	}

	/// <summary>La ventana con el área de contenido y un template implícito por tipo.</summary>
	private sealed class Escenario : IDisposable
	{
		private readonly Window _ventana;
		private readonly ContentControl _contenido;

		public Escenario()
		{
			_contenido = new ContentControl();
			_contenido.Resources.Add(new DataTemplateKey(typeof(PantallaA)), TemplatePara(typeof(PantallaA)));
			_contenido.Resources.Add(new DataTemplateKey(typeof(PantallaB)), TemplatePara(typeof(PantallaB)));

			_ventana = new Window
			{
				Content = _contenido,
				Width = 200,
				Height = 200,
				Left = -10000,
				Top = -10000,
				WindowStyle = WindowStyle.None,
				ShowInTaskbar = false,
				ShowActivated = false,
			};

			_ventana.Show();
		}

		/// <summary>La vista que el template generó para el contenido actual.</summary>
		public object? VistaActual =>
			VisualTreeHelper.GetChildrenCount(Presentador()) > 0 ? VisualTreeHelper.GetChild(Presentador(), 0) : null;

		/// <summary>Equivale a lo que hace <c>MainWindow</c> al cambiar <c>ViewModelActual</c>.</summary>
		public void Mostrar(Pantalla pantalla)
		{
			_contenido.Content = pantalla;
			ProcesarPendientes();
		}

		/// <summary>
		/// Pone en la ventana una vista sin template, con el comando enlazado y sin <c>DataContext</c>,
		/// y espera a que se cargue. Equivale a <c>UsuarioView</c> antes de que <c>MainWindow</c>
		/// asigne <c>UsuarioViewModel</c>.
		/// </summary>
		public FrameworkElement MostrarVistaSinDataContext()
		{
			var vista = new Border();
			vista.SetBinding(CargaDePantalla.ComandoProperty, new Binding(nameof(Pantalla.CargarCommand)));
			_ventana.Content = vista;
			ProcesarPendientes();

			return vista;
		}

		public void Asignar(FrameworkElement vista, Pantalla pantalla)
		{
			vista.DataContext = pantalla;
			ProcesarPendientes();
		}

		public void Dispose()
		{
			_ventana.Close();
			ProcesarPendientes();
		}

		/// <summary>
		/// Corre todo lo encolado por encima de <see cref="DispatcherPriority.ContextIdle"/>: layout,
		/// <c>Loaded</c>, render y la carga postergada de <see cref="CargaDePantalla"/>.
		/// </summary>
		private static void ProcesarPendientes() =>
			Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

		private ContentPresenter Presentador()
		{
			_contenido.ApplyTemplate();

			return (ContentPresenter) VisualTreeHelper.GetChild(_contenido, 0);
		}

		private static DataTemplate TemplatePara(Type tipo)
		{
			var vista = new FrameworkElementFactory(typeof(Border));
			vista.SetBinding(CargaDePantalla.ComandoProperty, new Binding(nameof(Pantalla.CargarCommand)));

			return new DataTemplate(tipo) { VisualTree = vista };
		}
	}

	private static void EjecutarEnSTA(Action accion)
	{
		Exception? error = null;

		var hilo = new Thread(() =>
		{
			try
			{
				accion();
			}
			catch (Exception ex)
			{
				error = ex;
			}
			finally
			{
				Dispatcher.CurrentDispatcher.InvokeShutdown();
			}
		});

		hilo.SetApartmentState(ApartmentState.STA);
		hilo.Start();
		hilo.Join();

		if (error is not null)
		{
			throw new Xunit.Sdk.XunitException(error.ToString());
		}
	}
	#endregion
}
