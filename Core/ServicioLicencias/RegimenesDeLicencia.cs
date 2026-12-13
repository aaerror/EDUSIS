using Domain.Licencias;

namespace Core.ServicioLicencias;

/// <summary>Regímenes de licencia, con el nombre que viaja en los DTOs.</summary>
public static class RegimenesDeLicencia
{
	public const string General = nameof(Regimen.General);
	public const string Suplente = nameof(Regimen.Suplente);
}
