using Domain.Shared;

namespace Domain.Licencias;

public interface ILicenciaRepository : IRepository<Licencia>
{
	Task<IReadOnlyCollection<Licencia>> BuscarLicenciasDeDocenteAsync(Guid docenteID);
	Task<Licencia?> BuscarPorIDYDocenteAsync(Guid licenciaID, Guid docenteID);

	/// <summary>Las licencias pendientes de aprobación de todos los docentes, de la más antigua a la más reciente.</summary>
	Task<IReadOnlyCollection<Licencia>> BuscarPendientesAsync();

	/// <summary>
	/// Las licencias aprobadas (<see cref="Estado.Activa"/>) de cualquiera de los docentes indicados,
	/// en una sola consulta.
	/// </summary>
	/// <remarks>
	/// No filtra por período: si la licencia está en curso lo decide <see cref="Licencia.EstaActiva"/>
	/// sobre el resultado, para no duplicar en la consulta la regla de vigencia de <c>RangoFechas</c>.
	/// </remarks>
	Task<IReadOnlyCollection<Licencia>> BuscarAprobadasDeDocentesAsync(IEnumerable<Guid> docentesIDs);

	/// <summary>
	/// Si el docente ya tiene otra licencia que ocupa algún día de <paramref name="periodo"/>, según
	/// <see cref="Licencia.SeSuperponeCon"/> y <see cref="Licencia.OcupaSuPeriodo"/>.
	/// </summary>
	/// <param name="licenciaExcluida">La licencia que se está modificando, que no choca consigo misma.</param>
	Task<bool> ExisteSuperpuestaAsync(Guid docenteID, RangoFechas periodo, Guid licenciaExcluida);
}
