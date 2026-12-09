using System.Runtime.CompilerServices;
using WPF_Desktop.Shared;

namespace WPF_Desktop.UnitTests;

/// <summary>
/// Lo que <c>App</c> hace antes de crear el primer elemento de WPF, hecho antes de la primera prueba.
/// </summary>
/// <remarks>
/// <see cref="CulturaDeLaAplicacion.Aplicar"/> sólo funciona antes de que WPF selle la metadata de
/// <c>Language</c>, y todas las pruebas comparten un proceso: aplicada desde una prueba, dependería de
/// que ninguna otra hubiera creado antes un <c>TextBlock</c>. Así, además, las vistas se construyen en
/// las pruebas con la misma cultura que en la aplicación.
/// </remarks>
internal static class InicializadorDeModulo
{
	[ModuleInitializer]
	internal static void Inicializar() =>
		CulturaDeLaAplicacion.Aplicar();
}
