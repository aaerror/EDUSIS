using Core.Shared.DTOs.Personas.Responses;

namespace Core.ServicioDocentes.DTOs.Responses;

public record PerfilDocenteResponse(Guid DocenteID, DatosPersonalesResponse InformacionPersonalDTO, DomicilioResponse DomicilioDTO, ContactoResponse ContactoDTO)
{
	// Fuera de los parámetros posicionales para no romper a quien ya construye el perfil: el
	// bloque de identificación del perfil los muestra y los corrige.
	public string Legajo { get; init; } = string.Empty;
	public string CUIL { get; init; } = string.Empty;
}
