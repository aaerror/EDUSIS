using Shouldly;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using WPF_Desktop.UnitTests.Dobles;
using Xunit;

namespace WPF_Desktop.UnitTests.Shared;

/// <summary>
/// Todo control de entrada y toda lista de las vistas tiene nombre para UI Automation, y todo estilo
/// de botón del tema activa el mecanismo que nombra al botón.
/// </summary>
public class NombreAccesibleDeControlesTests
{
	private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

	private static readonly string[] Entradas = { "TextBox", "ComboBox", "DatePicker", "PasswordBox" };
	private static readonly string[] Listas = { "ListView", "ListBox", "DataGrid" };

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Todo_control_de_las_vistas_tiene_nombre_accesible()
	{
		var vistas = Directory.GetFiles(RaizDelRepositorio.Resolver("WPF_Desktop/Views"), "*.xaml", SearchOption.AllDirectories);

		vistas.ShouldNotBeEmpty();
		vistas.SelectMany(SinNombre).ShouldBeEmpty();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Todo_estilo_de_boton_del_tema_nombra_al_boton()
	{
		var estilos = XDocument.Load(RaizDelRepositorio.Resolver("WPF_Desktop/Theme/EDUSIS_ButtonStyle.xaml"))
			.Descendants()
			.Where(x => x.Name.LocalName == "Style" && ((string?) x.Attribute("TargetType"))?.Contains("x:Type Button ") == true)
			.Where(x => x.Attribute("BasedOn") is null)
			.ToList();

		estilos.ShouldNotBeEmpty();
		estilos.Where(estilo => !estilo.Elements().Any(x => (string?) x.Attribute("Property") == "shared:Accesibilidad.NombrarBoton"))
			   .Select(estilo => (string?) estilo.Attribute(Xaml + "Key"))
			   .ShouldBeEmpty();
	}

	private static IEnumerable<string> SinNombre(string ruta)
	{
		var documento = XDocument.Load(ruta, LoadOptions.SetLineInfo);
		var rotulados = documento.Descendants()
			.Where(x => x.Name.LocalName == "Label")
			.Select(x => (string?) x.Attribute("Target"))
			.Where(x => x is not null)
			.ToList();

		return documento.Descendants()
			.Where(x => Entradas.Contains(x.Name.LocalName) || Listas.Contains(x.Name.LocalName))
			.Where(x => x.Attribute("AutomationProperties.Name") is null)
			.Where(x => !EsContenidoDeUnCampo(x))
			.Where(x => !rotulados.Any(destino => x.Attribute(Xaml + "Name") is { } nombre && destino!.Contains($"ElementName={nombre.Value} ")))
			.Select(x => $"{Path.GetFileName(ruta)}:{((System.Xml.IXmlLineInfo) x).LineNumber} {x.Name.LocalName}");
	}

	// El estilo Campo nombra sólo a su contenido directo: con un panel en el medio no llega al control.
	private static bool EsContenidoDeUnCampo(XElement control) =>
		control.Parent is { Name.LocalName: "HeaderedContentControl" } padre
		&& ((string?) padre.Attribute("Style"))?.Contains("ResourceKey=Campo") == true;
}
