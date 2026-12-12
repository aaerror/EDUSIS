using Domain.Docentes;
using Domain.Docentes.Puestos;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

internal class DocenteRepository : PersonaRepository<Docente>, IDocenteRepository
{
	private EdusisDBContext _context => (EdusisDBContext) Context;

	public DocenteRepository(EdusisDBContext context)
		: base(context) { }

	protected override IQueryable<Docente> Consulta() =>
		_context.Docentes.Include(x => x.Puestos);

	public async Task<IReadOnlyCollection<Docente>> BuscarSegunNombreCompletoAsync(string nombreCompleto) =>
		await Consulta()
			.Where(x =>
				EF.Functions.Like(x.DatosPersonales.Nombre.Trim().ToLower(), $"%{nombreCompleto.Trim().ToLower()}%") ||
				EF.Functions.Like(x.DatosPersonales.Apellido.Trim().ToLower(), $"%{nombreCompleto.Trim().ToLower()}%"))
			.ToListAsync();

	public async Task<IReadOnlyCollection<Docente>> BuscarActivosAsync() =>
		await Consulta().Where(x => x.Periodo.FechaFin == null).ToListAsync();

	public async Task<IReadOnlyCollection<Docente>> BuscarSegunPosicionAsync(Posicion posicion) =>
		await Consulta()
			.Where(x => x.Puestos.Any(p => p.Posicion == posicion && p.Estado == EstadoPuesto.Activo))
			.ToListAsync();

	public async Task<bool> ExisteDocenteConLegajoAsync(Guid docenteID, string legajo) =>
		await _context.Docentes.AnyAsync(x => x.Id == docenteID && x.Legajo == legajo);

	// Igualdad y no EF.Functions.Like: con Like, un "%" o un "_" en el texto del usuario daba
	// coincidencias falsas. Los índices únicos IX_DOCENTE_CUIL e IX_DOCENTE_LEGAJO cubren la carrera
	// entre esta consulta y el guardado.
	public async Task<bool> ExisteCuilAsync(string cuil, Guid? excluido = null) =>
		await _context.Docentes.AnyAsync(x => x.CUIL == cuil && (excluido == null || x.Id != excluido.Value));

	public async Task<bool> ExisteLegajoAsync(string legajo, Guid? excluido = null) =>
		await _context.Docentes.AnyAsync(x => x.Legajo == legajo && (excluido == null || x.Id != excluido.Value));

	// Contra todas las personas y no sólo docentes: el índice único del documento es de la tabla
	// persona, compartida con alumnos.
	public async Task<bool> ExisteDocumentoDeOtraPersonaAsync(string documento, Guid excluido) =>
		await _context.Personas.AnyAsync(x => x.DatosPersonales.Documento == documento && x.Id != excluido);

	// Sin Include de puestos: sólo hace falta el nombre. El formato lo da el dominio
	// (DatosPersonales.NombreCompleto), así que se arma en memoria sobre lo leído.
	public async Task<IReadOnlyDictionary<Guid, string>> NombresAsync(IEnumerable<Guid> docentesID)
	{
		var buscados = docentesID.Distinct().ToList();

		var docentes = await _context.Docentes
			.AsNoTracking()
			.Where(x => buscados.Contains(x.Id))
			.ToListAsync();

		return docentes.ToDictionary(x => x.Id, x => x.DatosPersonales.NombreCompleto());
	}
}
