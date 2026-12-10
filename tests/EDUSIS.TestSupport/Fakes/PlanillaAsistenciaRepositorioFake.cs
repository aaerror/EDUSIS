using Domain.Asistencias;
using Domain.Shared;

namespace EDUSIS.TestSupport.Fakes;

/// <summary>Repo fake de <see cref="PlanillaAsistencia"/> (<see cref="IPlanillaAsistenciaRepository"/>) sobre <c>List&lt;PlanillaAsistencia&gt;</c>.</summary>
public sealed class PlanillaAsistenciaRepositorioFake : RepositorioEnMemoria<PlanillaAsistencia>, IPlanillaAsistenciaRepository
{
	public Task<bool> ExistePlanillaAsync(Guid divisionID, DateTime fecha) =>
		Task.FromResult(_entidades.Any(x => x.DivisionID.Equals(divisionID) && x.Fecha == fecha.Date));

	public Task<PlanillaAsistencia?> BuscarPorDivisionYFechaAsync(Guid divisionID, DateTime fecha) =>
		Task.FromResult(_entidades.FirstOrDefault(x => x.DivisionID.Equals(divisionID) && x.Fecha == fecha.Date));

	public Task<int> ContarPorTipoAsync(Guid cursanteID, TipoAsistencia tipo, DateTime? desde = null, DateTime? hasta = null) =>
		Task.FromResult(_entidades
			.Where(p => (!desde.HasValue || p.Fecha >= desde.Value.Date) && (!hasta.HasValue || p.Fecha <= hasta.Value.Date))
			.SelectMany(p => p.Registros)
			.Count(r => r.CursanteID.Equals(cursanteID) && r.Tipo == tipo));

	public Task<IReadOnlyCollection<PlanillaAsistencia>> BuscarPorDivisionAsync(Guid divisionID) =>
		Task.FromResult((IReadOnlyCollection<PlanillaAsistencia>) _entidades
			.Where(x => x.DivisionID.Equals(divisionID))
			.OrderBy(x => x.Fecha)
			.ToList());

	public Task<IReadOnlyCollection<PlanillaAsistencia>> BuscarPorDivisionYRangoAsync(Guid divisionID, DateTime desde, DateTime hasta) =>
		Task.FromResult((IReadOnlyCollection<PlanillaAsistencia>) _entidades
			.Where(x => x.DivisionID.Equals(divisionID) && x.Fecha >= desde.Date && x.Fecha <= hasta.Date)
			.OrderBy(x => x.Fecha)
			.ToList());

	public Task<IReadOnlyCollection<PlanillaAsistencia>> BuscarPorRangoAsync(DateTime desde, DateTime hasta) =>
		Task.FromResult((IReadOnlyCollection<PlanillaAsistencia>) _entidades
			.Where(x => x.Fecha >= desde.Date && x.Fecha <= hasta.Date)
			.OrderBy(x => x.Fecha)
			.ToList());

	public Task<IReadOnlyCollection<PlanillaAsistencia>> BuscarPorCursantesAsync(IEnumerable<Guid> cursantesIDs)
	{
		var ids = cursantesIDs.Distinct().ToHashSet();
		if (ids.Count is 0)
		{
			return Task.FromResult((IReadOnlyCollection<PlanillaAsistencia>) Array.Empty<PlanillaAsistencia>());
		}

		return Task.FromResult((IReadOnlyCollection<PlanillaAsistencia>) _entidades
			.Where(x => x.Registros.Any(r => ids.Contains(r.CursanteID)))
			.OrderBy(x => x.Fecha)
			.ToList());
	}
}
