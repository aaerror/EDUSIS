using Domain.Personas;
using Domain.Shared;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

internal abstract class PersonaRepository<TEntity> : Repository<TEntity>, IPersonaRepository<TEntity>
	where TEntity : Persona
{
	protected EdusisDBContext DbContext => (EdusisDBContext) Context;

	public PersonaRepository(EdusisDBContext context)
		: base(context) { }

	// Igualdad y no EF.Functions.Like: el documento son dígitos validados, pero un comodín colado
	// en el texto daba coincidencias falsas.
	public async Task<bool> ExisteDocumentoAsync(string documento) =>
		await DbContext.Set<TEntity>().AnyAsync(x => x.DatosPersonales.Documento == documento);

	public async Task<bool> ExisteIDAsync(Guid id) =>
		await DbContext.Set<TEntity>().AnyAsync(x => x.Id.Equals(id));
}
