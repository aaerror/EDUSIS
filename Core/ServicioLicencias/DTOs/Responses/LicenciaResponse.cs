namespace Core.ServicioLicencias.DTOs.Responses;

// Articulo viaja como el nombre del artículo; su plazo legal lo publica ArticulosDeLicencia.
// Vencida: aprobada, con la fecha de fin pasada y sin finalizar; la pantalla la marca para que
// alguien registre el reintegro.
public record LicenciaResponse(Guid LicenciaID, Guid DocenteID, string Articulo, string Estado, int Dias, DateTime FechaInicio, DateTime? FechaFin, string? Observacion, bool Vencida = false);
