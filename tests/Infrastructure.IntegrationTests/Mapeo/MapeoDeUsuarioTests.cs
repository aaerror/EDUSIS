using Domain.Usuarios;
using EDUSIS.TestSupport.Builders;
using EDUSIS.TestSupport.Infraestructura;
using Infrastructure.IntegrationTests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Infrastructure.IntegrationTests.Mapeo;

/// <summary>
/// Persistir y releer un <see cref="Usuario"/> con roles. Verifica la relación
/// muchos-a-muchos <c>usuario</c> ↔ <c>roles</c> a través de la tabla puente <c>usuario_rol</c>.
/// </summary>
public sealed class MapeoDeUsuarioTests : BaseIntegracion
{
	public MapeoDeUsuarioTests(SqlServerFixture fixture)
		: base(fixture)
	{
	}

	[RequiereSqlServerFact]
	public async Task Un_usuario_con_rol_se_relee_con_su_rol()
	{
		var usuario = new UsuarioBuilder()
			.ConDocente(await SembrarDocenteAsync())
			.ConUsername("maría.gonzález")
			.ConRol("Docente")
			.Build();

		await SembrarUsuarioAsync(usuario);

		await using (var contexto = Fixture.CrearContexto())
		{
			var releido = await contexto.Set<Usuario>()
				.Include(x => x.Roles)
				.SingleAsync(x => x.Id == usuario.Id);

			releido.Username.ShouldBe("maría.gonzález");
			releido.PasswordSalt.ShouldBe(usuario.PasswordSalt);
			releido.PasswordHash.ShouldBe(usuario.PasswordHash);
			releido.Roles.ShouldContain(Rol.Docente);
		}
	}

	/// <remarks>
	/// Es lo que hace la pantalla de Usuarios: su contexto ya listó las cuentas con sus roles, así que
	/// EF rastrea un <see cref="Rol"/> materializado con el mismo Id que la instancia estática que
	/// trae el usuario nuevo. Degradar <c>Added</c> a <c>Unchanged</c> al guardar no alcanza: el
	/// conflicto salta antes, en el <c>Add</c>.
	/// </remarks>
	[RequiereSqlServerFact]
	public async Task Se_crea_un_usuario_con_un_rol_que_el_contexto_ya_leyo_de_otra_cuenta()
	{
		var existente = await SembrarUsuarioConRolAsync("docente.existente", "Docente");
		var docenteNuevo = await SembrarDocenteAsync();

		using (var uow = CrearUnidadDeTrabajo())
		{
			(await uow.Usuarios.BuscarPorDocenteAsync(existente.DocenteID)).ShouldNotBeNull();

			var nuevo = new UsuarioBuilder()
				.ConDocente(docenteNuevo)
				.ConUsername("docente.nuevo")
				.ConRol("Docente")
				.Build();

			await uow.Usuarios.AgregarAsync(nuevo);
			await uow.GuardarCambiosAsync();
		}

		await using var contexto = Fixture.CrearContexto();
		var releido = await contexto.Set<Usuario>()
			.Include(x => x.Roles)
			.SingleAsync(x => x.DocenteID == docenteNuevo);

		releido.Roles.ShouldContain(Rol.Docente);
	}

	/// <remarks>El mismo conflicto por el otro camino: asignar un rol a una cuenta existente.</remarks>
	[RequiereSqlServerFact]
	public async Task Se_asigna_a_una_cuenta_un_rol_que_el_contexto_ya_leyo_de_otra_cuenta()
	{
		var conElRol = await SembrarUsuarioConRolAsync("docente.con.rol", "Docente");
		var sinElRol = await SembrarUsuarioConRolAsync("admin.sin.rol", "Administrador");

		using (var uow = CrearUnidadDeTrabajo())
		{
			(await uow.Usuarios.BuscarPorDocenteAsync(conElRol.DocenteID)).ShouldNotBeNull();
			var usuario = await uow.Usuarios.BuscarPorDocenteAsync(sinElRol.DocenteID);

			usuario!.AgregarRol(Rol.Docente.Id);
			await uow.GuardarCambiosAsync();
		}

		await using var contexto = Fixture.CrearContexto();
		var releido = await contexto.Set<Usuario>()
			.Include(x => x.Roles)
			.SingleAsync(x => x.Id == sinElRol.Id);

		releido.Roles.ShouldContain(Rol.Docente);
		releido.Roles.ShouldContain(Rol.Admin);
	}

	private async Task<Usuario> SembrarUsuarioConRolAsync(string username, string rol)
	{
		var usuario = new UsuarioBuilder()
			.ConDocente(await SembrarDocenteAsync())
			.ConUsername(username)
			.ConRol(rol)
			.Build();

		await SembrarUsuarioAsync(usuario);
		return usuario;
	}
}
