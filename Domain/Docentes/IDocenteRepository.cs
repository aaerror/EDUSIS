using Domain.Docentes.Puestos;
using Domain.Personas;
using Domain.Shared;

namespace Domain.Docentes;

public interface IDocenteRepository : IPersonaRepository<Docente>
{
	/// <summary>
	/// Un texto sólo de dígitos busca por legajo o DNI exactos; si no, cada palabra tiene que aparecer
	/// en el nombre o en el apellido, así "Juan Pérez" encuentra a Pérez, Juan. Sin puestos y sin
	/// seguimiento: es para listar, no para modificar.
	/// </summary>
	Task<IReadOnlyCollection<Docente>> BuscarSegunNombreCompletoAsync(string termino);

	/// <summary>Legajos para listar, con sus puestos y sin seguimiento.</summary>
	Task<IReadOnlyCollection<Docente>> BuscarLegajosAsync(bool soloActivos);

	/// <summary>Docentes activos con sus puestos.</summary>
	Task<IReadOnlyCollection<Docente>> BuscarActivosAsync();
	Task<IReadOnlyCollection<Docente>> BuscarSegunPosicionAsync(Posicion posicion);
	Task<bool> ExisteDocenteConLegajoAsync(Guid docenteID, string legajo);
	/// <summary>Otro docente ya tiene ese CUIL. <paramref name="excluido"/> deja afuera al que se corrige.</summary>
	Task<bool> ExisteCuilAsync(string cuil, Guid? excluido = null);

	/// <summary>Otro docente ya tiene ese legajo. <paramref name="excluido"/> deja afuera al que se corrige.</summary>
	Task<bool> ExisteLegajoAsync(string legajo, Guid? excluido = null);

	/// <summary>
	/// Otra persona —docente o alumno— ya tiene ese documento: el índice único es de la tabla persona.
	/// </summary>
	Task<bool> ExisteDocumentoDeOtraPersonaAsync(string documento, Guid excluido);

	/// <summary>
	/// Nombre completo de cada docente pedido, activo o dado de baja: los listados históricos (las
	/// designaciones de una cátedra) tienen que nombrar también a quien ya no trabaja en la escuela.
	/// Un identificador que no existe no aparece en el resultado.
	/// </summary>
	Task<IReadOnlyDictionary<Guid, string>> NombresAsync(IEnumerable<Guid> docentesID);
}