using Domain.Docentes;
using Domain.Docentes.Puestos;

namespace EDUSIS.TestSupport.Fakes;

/// <summary>Repo fake de <see cref="Docente"/> (<see cref="IDocenteRepository"/>) sobre <c>List&lt;Docente&gt;</c>.</summary>
public sealed class DocenteRepositorioFake : RepositorioDePersonasEnMemoria<Docente>, IDocenteRepository
{
	/// <summary>CUILs que la prueba fuerza como inválidos, además de los ya presentes en el repo.</summary>
	public HashSet<string> CuilsInvalidos { get; } = new();

	/// <summary>Legajos que la prueba fuerza como inválidos, además de los ya presentes en el repo.</summary>
	public HashSet<string> LegajosInvalidos { get; } = new();

	/// <summary>Mismo criterio que el repositorio real: dígitos = legajo o DNI; si no, cada palabra.</summary>
	public Task<IReadOnlyCollection<Docente>> BuscarSegunNombreCompletoAsync(string termino)
	{
		var texto = termino.Trim();
		var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);

		bool Contiene(string campo, string palabra) =>
			campo.Contains(palabra, StringComparison.OrdinalIgnoreCase);

		IReadOnlyCollection<Docente> coincidencias = _entidades
			.Where(x => texto.Length > 0 && texto.All(char.IsDigit)
				? x.Legajo == texto || x.DatosPersonales.Documento == texto
				: palabras.All(p => Contiene(x.DatosPersonales.Nombre, p) || Contiene(x.DatosPersonales.Apellido, p)))
			.OrderBy(x => x.DatosPersonales.Apellido)
			.ThenBy(x => x.DatosPersonales.Nombre)
			.ToList();

		return Task.FromResult(coincidencias);
	}

	public Task<IReadOnlyCollection<Docente>> BuscarLegajosAsync(bool soloActivos)
	{
		IReadOnlyCollection<Docente> legajos = _entidades
			.Where(x => !soloActivos || x.Activo)
			.ToList();

		return Task.FromResult(legajos);
	}

	public Task<IReadOnlyCollection<Docente>> BuscarActivosAsync()
	{
		IReadOnlyCollection<Docente> activos = _entidades
			.Where(x => x.Activo)
			.ToList();

		return Task.FromResult(activos);
	}

	public Task<IReadOnlyCollection<Docente>> BuscarSegunPosicionAsync(Posicion posicion)
	{
		IReadOnlyCollection<Docente> coincidencias = _entidades
			.Where(x => x.Puestos.Any(p => p.Posicion == posicion && p.Estado == EstadoPuesto.Activo))
			.ToList();

		return Task.FromResult(coincidencias);
	}

	public Task<bool> ExisteDocenteConLegajoAsync(Guid docenteID, string legajo) =>
		Task.FromResult(_entidades.Any(x => x.Id.Equals(docenteID) && x.Legajo == legajo));

	public Task<bool> ExisteCuilAsync(string cuil, Guid? excluido = null) =>
		Task.FromResult(CuilsInvalidos.Contains(cuil) || _entidades.Any(x => x.CUIL == cuil && x.Id != excluido));

	public Task<bool> ExisteLegajoAsync(string legajo, Guid? excluido = null) =>
		Task.FromResult(LegajosInvalidos.Contains(legajo) || _entidades.Any(x => x.Legajo == legajo && x.Id != excluido));

	/// <summary>
	/// Documentos que la prueba fuerza como tomados por otra persona —un alumno, que este repo no
	/// ve—, además de los de los docentes presentes.
	/// </summary>
	public HashSet<string> DocumentosDeOtrasPersonas { get; } = new();

	public Task<bool> ExisteDocumentoDeOtraPersonaAsync(string documento, Guid excluido) =>
		Task.FromResult(DocumentosDeOtrasPersonas.Contains(documento)
			|| _entidades.Any(x => x.DatosPersonales.Documento == documento && x.Id != excluido));

	public Task<IReadOnlyDictionary<Guid, string>> NombresAsync(IEnumerable<Guid> docentesID) =>
		Task.FromResult((IReadOnlyDictionary<Guid, string>) _entidades
			.Where(x => docentesID.Contains(x.Id))
			.ToDictionary(x => x.Id, x => x.DatosPersonales.NombreCompleto()));
}
