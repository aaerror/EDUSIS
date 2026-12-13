using Domain.Licencias;

namespace Core.ServicioLicencias;

/// <summary>Estados de una licencia, con el nombre que viaja en los DTOs.</summary>
public static class EstadosDeLicencia
{
	public const string Pendiente = nameof(Estado.Pendiente);
	public const string Activa = nameof(Estado.Activa);
	public const string Rechazada = nameof(Estado.Rechazada);
	public const string Finalizada = nameof(Estado.Finalizada);
}
