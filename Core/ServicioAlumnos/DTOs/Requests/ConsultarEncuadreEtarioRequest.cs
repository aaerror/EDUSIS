namespace Core.ServicioAlumnos.DTOs.Requests;

/// <param name="NivelEducativo">Nombre del nivel, como viaja en <c>CursoResponse</c>.</param>
/// <param name="Grado">Nombre del grado, como viaja en <c>CursoResponse</c>.</param>
public record ConsultarEncuadreEtarioRequest(Guid AlumnoID, string NivelEducativo, string Grado);
