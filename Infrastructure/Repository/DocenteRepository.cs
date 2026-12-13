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

	public async Task<IReadOnlyCollection<Docente>> BuscarSegunNombreCompletoAsync(string termino)
	{
		var texto = termino.Trim();
		var consulta = _context.Docentes.AsNoTracking();

		// Legajo y DNI son sólo dígitos y un nombre nunca los tiene: no hace falta combinar los dos
		// criterios en la misma consulta.
		if (texto.Length > 0 && texto.All(char.IsDigit))
		{
			consulta = consulta.Where(x => x.Legajo == texto || x.DatosPersonales.Documento == texto);
		}
		else
		{
			// Cada palabra restringe: "Juan Pérez" exige "Juan" y "Pérez", cada una en el nombre o en
			// el apellido, y no la frase entera en uno de los dos.
			foreach (var palabra in texto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
			{
				var patron = $"%{EscaparLike(palabra)}%";
				consulta = consulta.Where(x =>
					EF.Functions.Like(x.DatosPersonales.Nombre, patron, ESCAPE_LIKE) ||
					EF.Functions.Like(x.DatosPersonales.Apellido, patron, ESCAPE_LIKE));
			}
		}

		return await consulta
			.OrderBy(x => x.DatosPersonales.Apellido)
			.ThenBy(x => x.DatosPersonales.Nombre)
			.ToListAsync();
	}

	public async Task<IReadOnlyCollection<Docente>> BuscarLegajosAsync(bool soloActivos) =>
		await Consulta()
			.AsNoTracking()
			.Where(x => !soloActivos || x.Periodo.FechaFin == null)
			.ToListAsync();

	private const string ESCAPE_LIKE = "\\";

	// Un "%", un "_" o un "[" escritos por el usuario son texto, no comodines.
	private static string EscaparLike(string texto) =>
		texto.Replace(ESCAPE_LIKE, ESCAPE_LIKE + ESCAPE_LIKE)
			 .Replace("%", ESCAPE_LIKE + "%")
			 .Replace("_", ESCAPE_LIKE + "_")
			 .Replace("[", ESCAPE_LIKE + "[");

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
