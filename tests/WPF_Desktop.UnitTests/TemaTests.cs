using Shouldly;
using System.Collections;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows;
using Xunit;

namespace WPF_Desktop.UnitTests;

/// <summary>
/// Humo del sistema visual: carga los diccionarios del tema y construye todas las vistas.
/// </summary>
/// <remarks>
/// <para>
/// Esto cubre un agujero real de WPF: un <c>StaticResource</c> con una clave que no existe
/// NO es error de compilación —el compilador de XAML genera el BAML sin resolver claves— y
/// revienta recién cuando se construye el árbol visual de esa pantalla. Hasta que alguien
/// abre esa pantalla exacta, el error no aparece.
/// </para>
/// <para>
/// Es exactamente lo que pasó con <c>LoginUsuarioView</c>, que pedía un estilo llamado
/// <c>TextBlock</c> inexistente: compilaba perfecto y tiraba abajo la aplicación al abrir el
/// acceso.
/// </para>
/// <para>
/// Todo corre en UN solo hilo STA y con UNA sola <see cref="Application"/>: WPF admite una
/// instancia por dominio y sus objetos tienen afinidad de hilo.
/// </para>
/// </remarks>
[Collection(ColeccionDeWPF.NOMBRE)]
public class TemaTests
{
	/// <summary>
	/// Diccionarios del tema EN EL MISMO ORDEN que <c>App.xaml</c>. El orden es parte del
	/// contrato: un <c>StaticResource</c> sólo ve claves ya cargadas.
	/// </summary>
	private static readonly string[] Diccionarios =
	{
		"Theme/EDUSIS_Converters.xaml",
		"Theme/EDUSIS_Brushes.xaml",
		"Theme/EDUSIS_Typography.xaml",
		"Theme/EDUSIS_Surfaces.xaml",
		"Theme/EDUSIS_Feedback.xaml",
		"Theme/EDUSIS_ButtonStyle.xaml",
		"Theme/EDUSIS_Labels.xaml",
		"Theme/EDUSIS_TextBlock.xaml",
		"Theme/EDUSIS_TextBox.xaml",
		"Theme/EDUSIS_ComboBox.xaml",
		"Theme/EDUSIS_DatePicker.xaml",
		"Theme/EDUSIS_DataGrid.xaml",
		"Theme/EDUSIS_ListView.xaml",
		"Theme/EDUSIS_Icons.xaml",
		"Theme/EDUSIS_Forms.xaml",
		"Shared/DataTemplate.xaml",
	};

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_tema_carga_y_todas_las_vistas_se_construyen()
	{
		EjecutarEnSTA(() =>
		{
			ArmarAplicacion();

			var fallas = new StringBuilder();

			foreach (var tipo in VistasYVentanas())
			{
				try
				{
					Activator.CreateInstance(tipo, nonPublic: true);
				}
				catch (Exception ex)
				{
					// La excepción real viaja adentro de la TargetInvocationException.
					var causa = ex.GetBaseException();
					fallas.AppendLine($"{tipo.FullName}: {causa.Message}");
				}
			}

			fallas.ToString().ShouldBeEmpty();
		});
	}

	/// <summary>
	/// El relleno del campo separa el texto del borde una sola vez.
	/// </summary>
	/// <remarks>
	/// WPF ya copia el <c>Padding</c> del control a <c>PART_ContentHost</c>: repetirlo en la plantilla
	/// como <c>Margin</c> lo duplicaba, y en los buscadores el cursor quedaba lejos de la lupa.
	/// </remarks>
	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("Txb.Campo")]
	[InlineData("Txb.Nota")]
	[InlineData("Txb.Dato")]
	[InlineData("Txb.Clave")]
	public void El_relleno_de_un_campo_de_texto_no_se_duplica(string estilo)
	{
		// El área de texto suma 2 px propios a cada lado; con el relleno duplicado sobran 34.
		const double TOLERANCIA = 4;

		EjecutarEnSTA(() =>
		{
			ArmarAplicacion();

			Control campo = estilo == "Txb.Clave" ? new PasswordBox() : new TextBox();
			campo.Style = (Style) Application.Current.FindResource(estilo);
			campo.Padding = new Thickness(34, 0, 11, 0);
			campo.Width = 300;
			campo.Measure(new Size(300, 200));
			campo.Arrange(new Rect(0, 0, 300, 200));
			campo.UpdateLayout();

			var areaDeTexto = Descendientes(campo).OfType<FrameworkElement>().Single(x => x.GetType().Name == "TextBoxView");
			var izquierda = areaDeTexto.TranslatePoint(new Point(0, 0), campo).X;

			izquierda.ShouldBeInRange(campo.Padding.Left, campo.Padding.Left + TOLERANCIA);
		});
	}

	/// <summary>
	/// Ningún diccionario de <c>Theme/</c> puede quedar afuera de la lista de arriba.
	/// </summary>
	/// <remarks>
	/// Sin esta comprobación, agregar un diccionario nuevo a <c>App.xaml</c> y olvidarlo acá
	/// dejaría la prueba anterior verde contra un tema incompleto, que es la peor clase de
	/// prueba: la que informa que todo anda porque no miró.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void La_prueba_del_tema_cubre_todos_los_diccionarios_del_proyecto()
	{
		var enDisco = RecursosDelEnsamblado()
			.Where(nombre => nombre.StartsWith("theme/", StringComparison.Ordinal)
						  && nombre.EndsWith(".baml", StringComparison.Ordinal))
			.Select(nombre => nombre.Replace(".baml", ".xaml", StringComparison.Ordinal))
			.OrderBy(nombre => nombre)
			.ToList();

		var cubiertos = Diccionarios
			.Select(ruta => ruta.ToLowerInvariant())
			.ToHashSet();

		enDisco.ShouldNotBeEmpty();
		enDisco.Where(nombre => !cubiertos.Contains(nombre)).ShouldBeEmpty();
	}

	/// <summary>
	/// El campo con error muestra el motivo DEBAJO del campo, y no sólo en el ToolTip.
	/// </summary>
	/// <remarks>
	/// <para>
	/// La plantilla <c>Campo</c> dibuja esa fila con un <c>DataTrigger</c> sobre
	/// <c>Content.(Validation.HasError)</c>, que es un camino de enlace encadenado hacia una
	/// propiedad adjunta: si estuviera mal escrito, WPF no falla ni avisa —se traga el enlace y
	/// no dibuja nada—. Construir la vista no alcanza para detectarlo, porque el error de
	/// enlace es silencioso; hace falta provocar un error de validación real y mirar el
	/// resultado.
	/// </para>
	/// <para>
	/// Importa porque es el único canal del mensaje para quien no usa mouse: un ToolTip exige
	/// apuntar, y sin esta fila lo único que queda es un borde rojo.
	/// </para>
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_campo_con_error_muestra_el_motivo_debajo_del_campo()
	{
		EjecutarEnSTA(() =>
		{
			var recursos = ArmarAplicacion().Resources;

			recursos["Txt.Error.Campo"].ShouldNotBeNull("el estilo del motivo tiene que estar en los recursos");
			recursos["Campo"].ShouldNotBeNull();

			// Un correo vacío: ContactoViewModel lo rechaza con [Required]. El formato lo valida el
			// dominio al guardar, así que no sirve para provocar el error en la vista.
			// global:: porque el namespace de las pruebas también tiene un ViewModels.
			// Se escribe y se borra: el campo nace vacío y asignarle vacío no dispararía la validación.
			var contacto = new global::WPF_Desktop.ViewModels.Shared.ContactoViewModel(null)
			{
				Email = "ana@escuela.edu.ar"
			};
			contacto.Email = string.Empty;

			var caja = new TextBox
			{
				Style = (Style) recursos["Txb.Campo"]
			};

			BindingOperations.SetBinding(caja, TextBox.TextProperty, new Binding("Email")
			{
				Source = contacto,
				Mode = BindingMode.TwoWay,
				UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
				ValidatesOnNotifyDataErrors = true
			});

			var campo = new HeaderedContentControl
			{
				Header = "Correo electrónico",
				Style = (Style) recursos["Campo"],
				Content = caja
			};

			campo.Measure(new Size(400, 400));
			campo.Arrange(new Rect(0, 0, 400, 400));

			Validation.GetHasError(caja)
					  .ShouldBeTrue("el enlace tendría que haber marcado el error del correo");

			var motivo = campo.Template.FindName("Error", campo) as TextBlock;

			motivo.ShouldNotBeNull("la plantilla Campo tiene que traer la fila del motivo");

			var diagnostico = $"texto='{motivo!.Text}', visibilidad={motivo.Visibility}";

			motivo.Text.ShouldNotBeNullOrWhiteSpace(diagnostico);
			motivo.Visibility.ShouldBe(Visibility.Visible, diagnostico);
		});
	}

	/// <summary>
	/// El control de un <c>Campo</c> se anuncia con su rótulo, y un nombre puesto a mano se respeta.
	/// </summary>
	/// <remarks>
	/// Regresión: UI Automation exponía los cuadros de edición y los combos sin nombre, porque el
	/// rótulo es un <c>Label</c> hermano y no el nombre del control.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_control_de_un_campo_toma_el_rotulo_como_nombre_accesible()
	{
		EjecutarEnSTA(() =>
		{
			var recursos = ArmarAplicacion().Resources;

			var caja = new TextBox();
			var conNombre = new TextBox();
			System.Windows.Automation.AutomationProperties.SetName(conNombre, "Correo del tutor");

			var campo = new HeaderedContentControl { Header = "Correo electrónico", Content = caja, Style = (Style) recursos["Campo"] };
			var otro = new HeaderedContentControl { Header = "Correo electrónico", Content = conNombre, Style = (Style) recursos["Campo"] };

			// En la aplicación el contenido escrito en XAML llega después que el estilo: lo cubre Loaded.
			campo.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
			otro.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));

			System.Windows.Automation.AutomationProperties.GetName(caja).ShouldBe("Correo electrónico");
			System.Windows.Automation.AutomationProperties.GetName(conNombre).ShouldBe("Correo del tutor");
		});
	}

	/// <remarks>
	/// Regresión: WPF sólo nombra al botón por su texto directo. Los de ícono y texto se anunciaban sin
	/// nombre y los de la ventana con el glifo; el rótulo suelto tampoco nombraba a su <c>Target</c>.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Un_boton_y_el_destino_de_un_rotulo_suelto_tienen_nombre_accesible()
	{
		EjecutarEnSTA(() =>
		{
			var recursos = ArmarAplicacion().Resources;

			var panel = new StackPanel();
			panel.Children.Add(new TextBlock { Text = "Registrar docente" });
			var conTexto = new Button { Content = panel, ToolTip = "Dar de alta", Style = (Style) recursos["Btn.Primario"] };
			var glifo = new Button { Content = "\uE922", ToolTip = "Maximizar", Style = (Style) recursos["Btn.Ventana"] };
			var caja = new TextBox();
			var rotulo = new Label { Content = "Buscar alumno", Target = caja, Style = (Style) recursos["Lbl.Campo"] };

			foreach (var control in new FrameworkElement[] { conTexto, glifo, rotulo })
			{
				control.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
			}

			System.Windows.Automation.AutomationProperties.GetName(conTexto).ShouldBe("Registrar docente");
			System.Windows.Automation.AutomationProperties.GetName(glifo).ShouldBe("Maximizar");
			System.Windows.Automation.AutomationProperties.GetName(caja).ShouldBe("Buscar alumno");

			glifo.ToolTip = "Restaurar";
			System.Windows.Automation.AutomationProperties.GetName(glifo).ShouldBe("Restaurar");
		});
	}

	/// <summary>
	/// El recuadro del combo muestra el campo de <c>DisplayMemberPath</c> y no la vista implícita del
	/// tipo del ítem.
	/// </summary>
	/// <remarks>
	/// Con <c>DisplayMemberPath</c>, WPF no llena <c>ItemTemplate</c>: instala un selector en
	/// <c>ItemTemplateSelector</c>. Si la plantilla de <c>Cmb.Campo</c> no se lo pasa al
	/// <c>ContentPresenter</c> de la selección, éste busca el <c>DataTemplate</c> implícito del tipo, y
	/// para <c>DivisionViewModel</c> hay uno que dibuja la ficha entera: el combo de Cátedras mostraba
	/// el encabezado "DIVISIÓN" en lugar de la letra elegida. La lista desplegable se veía bien.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_combo_muestra_el_campo_elegido_y_no_la_vista_implicita_del_item()
	{
		EjecutarEnSTA(() =>
		{
			var recursos = ArmarAplicacion().Resources;

			var division = new global::WPF_Desktop.ViewModels.Cursos.Divisiones.DivisionViewModel(
				new global::Core.ServicioDivisiones.DTOs.Responses.DivisionResponse(Guid.NewGuid(), "B", null, null, 0));

			var combo = new ComboBox
			{
				Style = (Style) recursos["Cmb.Campo"],
				DisplayMemberPath = "Descripcion",
				ItemsSource = new[] { division }
			};

			combo.SelectedItem = division;
			combo.Measure(new Size(300, 34));
			combo.Arrange(new Rect(0, 0, 300, 34));
			combo.UpdateLayout();

			var seleccion = combo.Template.FindName("Seleccion", combo) as ContentPresenter;
			seleccion.ShouldNotBeNull("la plantilla Cmb.Campo tiene que traer el presentador de la selección");

			var dibujado = Descendientes(seleccion!).ToList();

			dibujado.OfType<UserControl>()
					.Select(x => x.GetType().Name)
					.ShouldBeEmpty("el recuadro dibujó una vista entera en lugar del campo");
			dibujado.OfType<TextBlock>()
					.Select(x => x.Text)
					.ShouldContain("B");
		});
	}

	/// <remarks>
	/// <c>TabItemAutomationPeer</c> sólo expone el contenido de la pestaña elegida si la plantilla del
	/// <c>TabControl</c> nombra a su presentador <c>PART_SelectedContentHost</c>. Sin ese nombre, los
	/// formularios por pasos (alta de alumno y de docente) quedaban invisibles para UI Automation: un
	/// lector de pantalla no leía ningún campo, y no se podía recorrer la pantalla de forma automatizada.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Las_pestanas_nombran_al_presentador_que_lee_UI_Automation()
	{
		EjecutarEnSTA(() =>
		{
			var recursos = ArmarAplicacion().Resources;

			var pestanas = new TabControl { Style = (Style) recursos["Pestanas"] };
			pestanas.ApplyTemplate();

			pestanas.Template.FindName("PART_SelectedContentHost", pestanas)
					.ShouldBeOfType<ContentPresenter>("sin ese nombre UI Automation no ve el contenido de la pestaña elegida");
		});
	}

	/// <remarks>
	/// Las grillas son listados: ninguna usa la edición de celda. Sólo cinco declaraban
	/// <c>IsReadOnly</c> por su cuenta, y en las demás (cursantes, entre otras) un doble clic
	/// convertía el nombre del alumno en un cuadro de texto editable.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void La_grilla_es_de_solo_lectura()
	{
		EjecutarEnSTA(() =>
		{
			var recursos = ArmarAplicacion().Resources;

			var grilla = new DataGrid { Style = (Style) recursos["Grilla"] };

			grilla.IsReadOnly.ShouldBeTrue("una celda de listado no tiene que pasar a edición con doble clic");
		});
	}

	#region Infraestructura
	private static IEnumerable<DependencyObject> Descendientes(DependencyObject raiz)
	{
		for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(raiz); i++)
		{
			var hijo = System.Windows.Media.VisualTreeHelper.GetChild(raiz, i);

			yield return hijo;

			foreach (var nieto in Descendientes(hijo))
			{
				yield return nieto;
			}
		}
	}

	/// <summary>
	/// WPF admite UNA <see cref="Application"/> por dominio, y estas pruebas comparten proceso.
	/// </summary>
	private static Application ArmarAplicacion() =>
		Application.Current ?? new Application
		{
			Resources = ArmarRecursos()
		};

	private static ResourceDictionary ArmarRecursos()
	{
		var raiz = new ResourceDictionary();

		foreach (var ruta in Diccionarios)
		{
			raiz.MergedDictionaries.Add(new ResourceDictionary
			{
				Source = new Uri($"pack://application:,,,/WPF_Desktop;component/{ruta}", UriKind.Absolute)
			});
		}

		return raiz;
	}

	private static IEnumerable<Type> VistasYVentanas() =>
		typeof(App).Assembly
				   .GetTypes()
				   .Where(tipo => !tipo.IsAbstract
							   && !tipo.IsGenericTypeDefinition
							   && (tipo.IsSubclassOf(typeof(UserControl)) || tipo.IsSubclassOf(typeof(Window)))
							   && tipo.GetConstructor(Type.EmptyTypes) is not null)
				   .OrderBy(tipo => tipo.FullName);

	private static IEnumerable<string> RecursosDelEnsamblado()
	{
		var ensamblado = typeof(App).Assembly;

		using var flujo = ensamblado.GetManifestResourceStream($"{ensamblado.GetName().Name}.g.resources");
		if (flujo is null)
		{
			return Enumerable.Empty<string>();
		}

		using var lector = new ResourceReader(flujo);

		return lector.Cast<DictionaryEntry>()
					 .Select(entrada => (string) entrada.Key)
					 .ToList();
	}

	/// <summary>
	/// xUnit corre en hilos MTA; WPF exige STA. Las excepciones del hilo se vuelven a lanzar
	/// acá para que la prueba falle con la causa real y no por tiempo de espera.
	/// </summary>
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
