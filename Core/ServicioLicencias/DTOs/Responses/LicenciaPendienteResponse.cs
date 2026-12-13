namespace Core.ServicioLicencias.DTOs.Responses;

// Una fila de la bandeja de pendientes: la licencia más el nombre de su docente, que vive en otro
// agregado y la bandeja no tiene cómo resolver. Articulo es el nombre; su plazo, ArticulosDeLicencia.
public record LicenciaPendienteResponse(Guid LicenciaID, Guid DocenteID, string Docente, string Articulo, int Dias, DateTime FechaInicio, DateTime? FechaFin, string? Observacion);
