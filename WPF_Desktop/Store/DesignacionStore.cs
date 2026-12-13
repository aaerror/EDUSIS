using System;

namespace WPF_Desktop.Store;

/// <summary>
/// Docente que se eligió designar desde su ficha. Situación de revista lo lee al cargar para abrir
/// el alta a su nombre, sin pasar por el buscador, y lo vacía.
/// </summary>
/// <remarks>
/// Store y no mensajero: cuando nace el dato, la pantalla de Situación de revista todavía no existe
/// (entre medio está la elección de la cátedra).
/// </remarks>
internal class DesignacionStore : IEstadoDeSesion
{
	public Guid? DocenteID { get; set; }

	public string NombreCompleto { get; set; } = string.Empty;

	public void Limpiar()
	{
		DocenteID = null;
		NombreCompleto = string.Empty;
	}
}
