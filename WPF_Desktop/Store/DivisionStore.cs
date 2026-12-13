using System;
namespace WPF_Desktop.Store;

/// <summary>
/// División elegida en la pantalla de divisiones: el identificador y la descripción (la letra), que
/// las pantallas de cursantes y de asistencia muestran en su ruta.
/// </summary>
/// <remarks>
/// No guarda un <c>DivisionViewModel</c> (acoplaría las pantallas por su tipo de presentación) ni el
/// <c>DivisionResponse</c> completo: <c>PreceptorID</c>, <c>Preceptor</c> y <c>Cursantes</c> no los
/// lee ningún destino y en un Singleton que nadie limpia quedarían obsoletos en cuanto alguien
/// cambie el preceptor de la división. Es un record y no un <c>Guid?</c> para que los tres stores
/// de este drill-down se lean igual y para poder sumarle contexto sin tocar a los consumidores.
/// </remarks>
internal sealed record DivisionSeleccionada(Guid DivisionID, string Descripcion);

internal class DivisionStore : IEstadoDeSesion
{
	public DivisionSeleccionada? Division { get; set; }

	public void Limpiar() =>
		Division = null!;
}
