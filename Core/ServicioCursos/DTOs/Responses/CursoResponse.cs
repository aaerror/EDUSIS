namespace Core.ServicioCursos.DTOs.Responses;

/// <summary>Un curso con el nombre de su grado y de su nivel; su texto legible lo da <c>Catalogo.DescribirGrado</c>.</summary>
public record CursoResponse(Guid CursoID, string Grado, string NivelEducativo);
