namespace Core.ServicioDocentes.DTOs.Responses;

/// <param name="Puestos">
/// Los puestos que ocupan una posición hoy: en ejercicio o pendientes. Los finalizados no cuentan
/// para el índice. Vacío cuando la consulta no los trae.
/// </param>
/// <param name="EnLicencia">Tiene hoy una licencia aprobada en curso.</param>
public record LegajoDocenteResponse(Guid DocenteID, string NombreCompleto, string DNI, string CUIL, string Legajo, DateTime FechaInicio, DateTime? FechaFin, bool Activo,
									IReadOnlyCollection<PuestoEnIndiceResponse>? Puestos = null, bool EnLicencia = false);

/// <param name="Estado"><c>Activo</c> (en ejercicio) o <c>Pendiente</c>, como en <c>EstadosDePuesto</c>.</param>
public record PuestoEnIndiceResponse(string Posicion, string Estado);
