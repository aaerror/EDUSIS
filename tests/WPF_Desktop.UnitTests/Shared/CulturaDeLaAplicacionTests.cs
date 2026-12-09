using Shouldly;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using WPF_Desktop.Shared;
using Xunit;

namespace WPF_Desktop.UnitTests.Shared;

/// <summary>
/// Los bindings formatean fechas en formato argentino, en <c>TextBlock</c> y en <c>Run</c>.
/// </summary>
/// <remarks>
/// La cultura la aplica <see cref="InicializadorDeModulo"/> antes de cualquier prueba, como
/// <c>App</c> antes de cualquier elemento. El 8 de diciembre es el caso que delataba el defecto: en
/// <c>en-US</c> sale "12/8/2026", que en Argentina se lee como 12 de agosto.
/// </remarks>
[Collection(ColeccionDeWPF.NOMBRE)]
public class CulturaDeLaAplicacionTests
{
	private static readonly DateTime OchoDeDiciembre = new(2026, 12, 8);

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Un_TextBlock_formatea_la_fecha_en_formato_argentino() =>
		EjecutarEnSTA(() =>
		{
			var texto = new TextBlock { DataContext = OchoDeDiciembre };
			texto.SetBinding(TextBlock.TextProperty, new Binding { StringFormat = "d" });

			ComoEnArgentina(texto.Text);
		});

	/// <summary>
	/// El caso de Situación de revista ("Suplente · desde el …"): <c>Run</c> no hereda el valor por
	/// defecto del <c>TextBlock</c> que lo contiene.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Un_Run_formatea_la_fecha_en_formato_argentino() =>
		EjecutarEnSTA(() =>
		{
			var fecha = new Run();
			var texto = new TextBlock { DataContext = OchoDeDiciembre };
			texto.Inlines.Add(fecha);
			fecha.SetBinding(Run.TextProperty, new Binding { StringFormat = "d", Mode = BindingMode.OneWay });

			ComoEnArgentina(fecha.Text);
		});

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Aplicarla_de_nuevo_no_falla() =>
		Should.NotThrow(CulturaDeLaAplicacion.Aplicar);

	/// <summary>
	/// Compara contra el patrón corto de <c>es-AR</c> y no contra un texto fijo: el patrón sale de los
	/// datos de cultura del sistema (hoy "8/12/2026") y puede variar entre versiones de ICU.
	/// </summary>
	private static void ComoEnArgentina(string texto)
	{
		texto.ShouldBe(OchoDeDiciembre.ToString("d", CulturaDeLaAplicacion.Cultura));
		texto.ShouldNotBe(OchoDeDiciembre.ToString("d", System.Globalization.CultureInfo.GetCultureInfo("en-US")));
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
