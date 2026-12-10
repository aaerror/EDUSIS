using Domain.Shared;
using Shouldly;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using WPF_Desktop.Shared;
using Xunit;

namespace WPF_Desktop.UnitTests.Shared;

/// <summary>
/// Los bindings de las vistas escriben las fechas con los patrones de <see cref="Fechas"/> y en
/// español, en <c>TextBlock</c> y en <c>Run</c>.
/// </summary>
/// <remarks>
/// <para>
/// La cultura la aplica <see cref="InicializadorDeModulo"/> antes de cualquier prueba, como
/// <c>App</c> antes de cualquier elemento.
/// </para>
/// <para>
/// El patrón fija el orden de día, mes y año, pero los nombres del día y del mes y el separador los
/// pone el <c>Language</c> del elemento: sin <see cref="CulturaDeLaAplicacion"/> el formato largo
/// saldría "Tuesday, 8 de December de 2026". El 8 de diciembre es además el caso que delataba el
/// defecto original: en <c>en-US</c>, <c>StringFormat=d</c> daba "12/8/2026".
/// </para>
/// </remarks>
[Collection(ColeccionDeWPF.NOMBRE)]
public class CulturaDeLaAplicacionTests
{
	private static readonly DateTime OchoDeDiciembre = new(2026, 12, 8);

	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData(Fechas.PATRON_CORTO, "08/12/2026")]
	[InlineData(Fechas.PATRON_LARGO, "martes, 8 de diciembre de 2026")]
	public void Un_TextBlock_escribe_la_fecha_con_el_patron_y_en_espanol(string patron, string esperado) =>
		EjecutarEnSTA(() =>
		{
			var texto = new TextBlock { DataContext = OchoDeDiciembre };
			texto.SetBinding(TextBlock.TextProperty, new Binding { StringFormat = patron });

			texto.Text.ShouldBe(esperado);
		});

	/// <summary>
	/// El caso de Situación de revista ("Suplente · desde el …"): <c>Run</c> no hereda el valor por
	/// defecto del <c>TextBlock</c> que lo contiene.
	/// </summary>
	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData(Fechas.PATRON_CORTO, "08/12/2026")]
	[InlineData(Fechas.PATRON_LARGO, "martes, 8 de diciembre de 2026")]
	public void Un_Run_escribe_la_fecha_con_el_patron_y_en_espanol(string patron, string esperado) =>
		EjecutarEnSTA(() =>
		{
			var fecha = new Run();
			var texto = new TextBlock { DataContext = OchoDeDiciembre };
			texto.Inlines.Add(fecha);
			fecha.SetBinding(Run.TextProperty, new Binding { StringFormat = patron, Mode = BindingMode.OneWay });

			fecha.Text.ShouldBe(esperado);
		});

	/// <remarks>
	/// Afirma primero que la cultura ya estaba aplicada: si esta prueba corriera antes que las otras
	/// sin el inicializador de módulo, su llamada a <c>Aplicar</c> taparía la falta.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Ya_esta_aplicada_al_empezar_y_aplicarla_de_nuevo_no_falla()
	{
		var idioma = (System.Windows.Markup.XmlLanguage) System.Windows.FrameworkElement.LanguageProperty
			.GetMetadata(typeof(TextBlock))
			.DefaultValue;

		// XmlLanguage normaliza la etiqueta ("es-ar") y guarda una instancia por idioma.
		idioma.ShouldBeSameAs(System.Windows.Markup.XmlLanguage.GetLanguage(Fechas.Cultura.IetfLanguageTag));
		Should.NotThrow(CulturaDeLaAplicacion.Aplicar);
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
		});

		hilo.SetApartmentState(ApartmentState.STA);
		hilo.Start();
		hilo.Join();

		if (error is not null)
		{
			throw new Xunit.Sdk.XunitException(error.ToString());
		}
	}
}
