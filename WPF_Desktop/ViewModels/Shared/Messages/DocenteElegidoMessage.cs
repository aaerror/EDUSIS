using System;

namespace WPF_Desktop.ViewModels.Shared.Messages;

/// <summary>
/// Resultado del buscador de docentes: el modal avisa a quien lo abrió cuál se eligió.
/// </summary>
/// <remarks>
/// El modal no conoce a sus llamadores. <c>ModalNavigationService</c> construye el ViewModel con una
/// fábrica sin parámetros, así que no hay por dónde pasarle una devolución de llamada: el resultado
/// viaja por el mensajero, y el que lo abrió ya existe cuando se envía.
///
/// Lleva valores y no el ViewModel de la fila: las dos pantallas que lo reciben sólo necesitan el
/// identificador para la operación y el nombre para confirmarla, y un ViewModel en un mensaje ata al
/// receptor a la pantalla que lo emitió.
/// </remarks>
internal sealed record DocenteElegidoMessage(Guid DocenteID, string NombreCompleto);
