namespace Core.ServicioAsistencias.DTOs.Responses;

/// <param name="Tipo">Nombre del tipo de asistencia (<see cref="TiposDeAsistencia"/>).</param>
/// <param name="EsFalta">Si el registro cuenta como falta del alumno: ausencia o inasistencia.</param>
public record RegistroAsistenciaResponse(Guid CursanteID, string Tipo, bool EsFalta, TimeSpan? Minutos, string? Observacion);
