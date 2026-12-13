using Shouldly;
// El SDK de WPF excluye System.IO de los implicit usings, a diferencia del SDK normal: hay que importarlo a mano.
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using WPF_Desktop.UnitTests.Dobles;
using Xunit;

namespace WPF_Desktop.UnitTests.Shared;

/// <summary>
/// La presentación no usa <c>Domain</c>: lo que necesita de él lo publica <c>Core</c> (catálogos,
/// estados, plazos, encuadre etario) y viaja como texto en los DTOs.
/// </summary>
/// <remarks>
/// <para>
/// Quitar el <c>ProjectReference</c> a <c>Domain</c> no alcanza: <c>WPF_Desktop</c> referencia a
/// <c>Core</c> e <c>Infrastructure</c>, que dependen de <c>Domain</c>, y la referencia transitiva
/// del SDK deja sus tipos a la vista. Esta guarda es la que cierra la puerta.
/// </para>
/// <para>
/// Núcleo compartido admitido: <c>Permiso</c> y <c>Rol</c> (los expone <c>ISesionActual</c> de
/// <c>Core</c>), <c>Enumeration</c> (su base, para listar roles) y <c>Fechas</c> (formato de fecha
/// de toda la aplicación, también en XAML). Cualquier otro tipo de <c>Domain</c> hace fallar la guarda.
/// </para>
/// <para>
/// Son dos comprobaciones porque ninguna ve todo. Los metadatos del ensamblado listan cada tipo
/// referenciado sin confundirlo con una propiedad del mismo nombre, pero <c>nameof(Enum.Miembro)</c>
/// se compila a una cadena y el XAML va en BAML. El texto ve esos dos casos.
/// </para>
/// </remarks>
public class DependenciaDeDomainTests
{
	private static readonly HashSet<string> NucleoCompartido = new()
	{
		"Domain.Usuarios.Permiso",
		"Domain.Usuarios.Rol",
		"Domain.Shared.Enumeration",
		"Domain.Shared.Fechas",
	};

	private static readonly string[] EspaciosAdmitidos = { "Domain.Usuarios", "Domain.Shared" };

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_ensamblado_de_la_UI_solo_referencia_el_nucleo_compartido_de_Domain()
	{
		var ensamblado = typeof(WPF_Desktop.Shared.Grados).Assembly.Location;

		using var lector = new PEReader(File.OpenRead(ensamblado));
		var metadatos = lector.GetMetadataReader();

		var tiposDeDomain = metadatos.TypeReferences
			.Select(metadatos.GetTypeReference)
			.Select(x => $"{metadatos.GetString(x.Namespace)}.{metadatos.GetString(x.Name)}")
			.Where(x => x.StartsWith("Domain.", StringComparison.Ordinal))
			.Distinct()
			.OrderBy(x => x)
			.ToList();

		tiposDeDomain.Where(x => !NucleoCompartido.Contains(x))
			.ShouldBeEmpty("tipos de Domain referenciados por WPF_Desktop fuera del núcleo compartido: publicarlos desde Core");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_codigo_de_la_UI_no_importa_ni_nombra_otros_espacios_de_Domain()
	{
		var usingAjeno = new Regex(@"^\s*using\s+(Domain(\.\w+)*)\s*;", RegexOptions.Multiline);
		var nombreCalificado = new Regex(@"(?<![\w.])Domain\.(\w+)\.");

		var infractores = new List<string>();

		foreach (var ruta in Fuentes("*.cs"))
		{
			var codigo = SinComentarios(File.ReadAllText(ruta));

			var usings = usingAjeno.Matches(codigo).Select(m => m.Groups[1].Value)
				.Where(x => !EspaciosAdmitidos.Contains(x));
			var calificados = nombreCalificado.Matches(codigo).Select(m => $"Domain.{m.Groups[1].Value}")
				.Where(x => !EspaciosAdmitidos.Contains(x));

			infractores.AddRange(usings.Concat(calificados).Distinct().Select(x => $"{Relativa(ruta)}: {x}"));
		}

		infractores.ShouldBeEmpty("archivos de WPF_Desktop que usan Domain fuera de Usuarios (Permiso, Rol) y Shared (Enumeration, Fechas)");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_XAML_solo_usa_Fechas_de_Domain()
	{
		var espacio = new Regex(@"xmlns:(\w+)=""clr-namespace:(Domain[\w.]*);assembly=Domain""");

		var infractores = new List<string>();

		foreach (var ruta in Fuentes("*.xaml"))
		{
			var xaml = Regex.Replace(File.ReadAllText(ruta), "<!--.*?-->", string.Empty, RegexOptions.Singleline);

			foreach (Match declaracion in espacio.Matches(xaml))
			{
				var prefijo = declaracion.Groups[1].Value;
				var nombreEspacio = declaracion.Groups[2].Value;

				if (nombreEspacio != "Domain.Shared")
				{
					infractores.Add($"{Relativa(ruta)}: {nombreEspacio}");
					continue;
				}

				var tipos = Regex.Matches(xaml, $@"(?<![\w]){prefijo}:(\w+)")
					.Select(m => m.Groups[1].Value)
					.Where(x => x != "Fechas")
					.Distinct();

				infractores.AddRange(tipos.Select(x => $"{Relativa(ruta)}: Domain.Shared.{x}"));
			}
		}

		infractores.ShouldBeEmpty("vistas que usan tipos de Domain distintos de Fechas: publicarlos desde Core");
	}

	private static IEnumerable<string> Fuentes(string patron)
	{
		var separador = Path.DirectorySeparatorChar;

		return Directory.EnumerateFiles(RaizDelRepositorio.Resolver("WPF_Desktop"), patron, SearchOption.AllDirectories)
			.Where(f => !f.Contains($"{separador}obj{separador}") && !f.Contains($"{separador}bin{separador}"));
	}

	private static string SinComentarios(string fuente)
	{
		fuente = Regex.Replace(fuente, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

		return string.Join("\n", fuente.Split('\n').Select(l => Regex.Replace(l, @"//.*$", string.Empty)));
	}

	private static string Relativa(string ruta) =>
		Path.GetRelativePath(RaizDelRepositorio.Resolver("WPF_Desktop"), ruta);
}
