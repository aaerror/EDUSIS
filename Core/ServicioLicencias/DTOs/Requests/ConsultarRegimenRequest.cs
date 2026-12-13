namespace Core.ServicioLicencias.DTOs.Requests;

/// <summary>El régimen depende de los cargos con que el docente revista el día que empieza la licencia.</summary>
public record ConsultarRegimenRequest(Guid DocenteID, DateTime FechaInicio);
