namespace Core.ServicioDocentes.DTOs.Requests;

public record CorregirIdentificacionDocenteRequest(Guid DocenteID, string Legajo, string CUIL, string Documento);
