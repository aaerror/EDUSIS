using Shouldly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using WPF_Desktop.Shared;
using Xunit;

namespace WPF_Desktop.UnitTests.Shared;

/// <summary>
/// UI Automation usa el <c>ToString</c> del elemento enlazado como nombre de cada fila. Sin
/// redefinirlo, un lector de pantalla anuncia el nombre de la clase; en un <c>record</c>, todos sus
/// campos con los Guid incluidos.
/// </summary>
public class NombreAccesibleDeFilasTests
{
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Todo_elemento_de_una_coleccion_de_la_presentacion_define_su_ToString()
	{
		var presentacion = typeof(Migaja).Assembly;

		var elementos = presentacion.GetTypes()
			.SelectMany(tipo => tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance))
			.Select(propiedad => ElementoDe(propiedad.PropertyType))
			.Where(elemento => elemento is { IsClass: true } && elemento.Assembly == presentacion)
			.Distinct()
			.ToList();

		elementos.ShouldNotBeEmpty();
		elementos.Where(elemento => !DefineToString(elemento!))
				 .Select(elemento => elemento!.Name)
				 .ShouldBeEmpty();
	}

	private static Type? ElementoDe(Type tipo) =>
		tipo.GetInterfaces().Append(tipo)
			.FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEnumerable<>))
			?.GetGenericArguments()[0];

	private static bool DefineToString(Type tipo)
	{
		var metodo = tipo.GetMethod(nameof(ToString), Type.EmptyTypes)!;

		return metodo.DeclaringType!.Assembly == tipo.Assembly
			&& metodo.GetCustomAttribute<CompilerGeneratedAttribute>() is null;
	}
}
