using Domain.Usuarios;
using Domain.Usuarios.Exceptions;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Usuarios;

/// <summary>
/// Agregado <see cref="Usuario"/>: alta con validación de docente, usuario y credenciales, y
/// gestión de <see cref="Rol"/> (alta/baja y unicidad). Cada regla tiene su excepción en
/// <c>Domain/Usuarios/Exceptions/</c>; sólo la falta de credenciales, que calcula el llamador, es
/// <see cref="ArgumentNullException"/>.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class UsuarioTests
{
	#region Alta
	[Fact]
	public void Un_usuario_nuevo_guarda_docente_username_y_credenciales_sin_roles()
	{
		var docenteID = Guid.NewGuid();

		var usuario = new UsuarioBuilder().ConDocente(docenteID).ConUsername("maria.gonzalez").Build();

		usuario.DocenteID.ShouldBe(docenteID);
		usuario.Username.ShouldBe("maria.gonzalez");
		usuario.PasswordSalt.ShouldNotBeNullOrWhiteSpace();
		usuario.PasswordHash.ShouldNotBeNullOrWhiteSpace();
		usuario.Roles.ShouldBeEmpty();
	}

	[Fact]
	public void Un_usuario_sin_docente_lanza_UsuarioSinDocenteException()
	{
		Should.Throw<UsuarioSinDocenteException>(() => new Usuario(Guid.Empty, "maria.gonzalez", "salt", "hash"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Un_usuario_sin_nombre_lanza_NombreUsuarioRequeridoException(string username)
	{
		Should.Throw<NombreUsuarioRequeridoException>(() => new Usuario(Guid.NewGuid(), username, "salt", "hash"));
	}

	[Fact]
	public void Un_usuario_sin_hash_o_sin_salt_lanza_ArgumentNullException()
	{
		Should.Throw<ArgumentNullException>(() => new Usuario(Guid.NewGuid(), "maria.gonzalez", null!, "hash"));
		Should.Throw<ArgumentNullException>(() => new Usuario(Guid.NewGuid(), "maria.gonzalez", "salt", null!));
	}
	#endregion

	#region Roles
	[Fact]
	public void AgregarRol_asigna_el_rol_por_su_descripcion()
	{
		var usuario = new UsuarioBuilder().Build();

		usuario.AgregarRol("Administrador");

		usuario.Roles.ShouldHaveSingleItem().ShouldBe(Rol.Admin);
	}

	[Fact]
	public void AgregarRol_dos_veces_el_mismo_rol_lanza_RolYaAsignadoException()
	{
		var usuario = new UsuarioBuilder().ConRol("Docente").Build();

		Should.Throw<RolYaAsignadoException>(() => usuario.AgregarRol("Docente"));
	}

	[Fact]
	public void AgregarRol_con_una_descripcion_desconocida_lanza_RolInexistenteException()
	{
		var usuario = new UsuarioBuilder().Build();

		Should.Throw<RolInexistenteException>(() => usuario.AgregarRol("Bedel"));
	}

	[Fact]
	public void QuitarRol_desasigna_un_rol_existente()
	{
		var usuario = new UsuarioBuilder().ConRol("Docente").ConRol("Secretaria").Build();

		usuario.QuitarRol("Docente");

		usuario.Roles.ShouldHaveSingleItem().ShouldBe(Rol.Secretaria);
	}

	[Fact]
	public void QuitarRol_de_un_rol_no_asignado_lanza_RolNoAsignadoException()
	{
		var usuario = new UsuarioBuilder().Build();

		Should.Throw<RolNoAsignadoException>(() => usuario.QuitarRol("Dirección"));
	}
	#endregion

	#region Credenciales
	[Fact]
	public void CambiarPassword_actualiza_salt_y_hash()
	{
		var usuario = new UsuarioBuilder().Build();

		usuario.CambiarPassword("nuevo-salt", "nuevo-hash");

		usuario.PasswordSalt.ShouldBe("nuevo-salt");
		usuario.PasswordHash.ShouldBe("nuevo-hash");
	}
	#endregion

	#region Roles por Id
	// Las sobrecargas por Id son las que deben usar los casos de uso y la interfaz.
	// Las de string se conservan para el seeder y los builders, donde el
	// literal está a la vista de quien lo escribe.
	[Fact]
	public void AgregarRol_por_Id_asigna_el_mismo_rol_que_por_descripcion()
	{
		var porId = new UsuarioBuilder().Build();
		var porDescripcion = new UsuarioBuilder().Build();

		porId.AgregarRol(Rol.SecretariaAcademica.Id);
		porDescripcion.AgregarRol(Rol.SecretariaAcademica.Descripcion);

		porId.Roles.ShouldBe(porDescripcion.Roles);
	}

	[Fact]
	public void AgregarRol_por_Id_dos_veces_lanza_RolYaAsignadoException()
	{
		var usuario = new UsuarioBuilder().Build();
		usuario.AgregarRol(Rol.Admin.Id);

		Should.Throw<RolYaAsignadoException>(() => usuario.AgregarRol(Rol.Admin.Id));
	}

	[Fact]
	public void AgregarRol_por_Id_rechaza_un_Id_que_no_esta_en_el_catalogo()
	{
		// Sin esto, un Id suelto crearía un rol fantasma: la atribución rol → permisos se resuelve
		// por Id, así que un Id desconocido daría un usuario con cero permisos en silencio.
		var usuario = new UsuarioBuilder().Build();

		Should.Throw<RolInexistenteException>(() => usuario.AgregarRol(99));
	}

	[Fact]
	public void QuitarRol_por_Id_lo_saca()
	{
		var usuario = new UsuarioBuilder().Build();
		usuario.AgregarRol(Rol.Preceptoria.Id);

		usuario.QuitarRol(Rol.Preceptoria.Id);

		usuario.Roles.ShouldBeEmpty();
	}

	[Fact]
	public void QuitarRol_por_Id_de_un_rol_que_no_tiene_lanza_RolNoAsignadoException()
	{
		var usuario = new UsuarioBuilder().Build();

		Should.Throw<RolNoAsignadoException>(() => usuario.QuitarRol(Rol.Direccion.Id));
	}

	[Fact]
	public void Las_dos_sobrecargas_operan_sobre_la_misma_coleccion()
	{
		// Asignado por descripción, quitado por Id: si cada sobrecarga mirara su propia lista, o si
		// la igualdad de Rol no fuera por Id, esto fallaría. Importa porque el seeder usa una y la
		// pantalla la otra, sobre las mismas cuentas.
		var usuario = new UsuarioBuilder().Build();
		usuario.AgregarRol(Rol.Docente.Descripcion);

		usuario.QuitarRol(Rol.Docente.Id);

		usuario.Roles.ShouldBeEmpty();
	}
	#endregion

	#region Eliminar
	[Fact]
	public void ValidarSePuedeEliminar_la_unica_cuenta_administradora_lanza_UltimoAdministradorException()
	{
		var usuario = new UsuarioBuilder().ConRol(Rol.Admin.Descripcion).Build();

		Should.Throw<UltimoAdministradorException>(() => usuario.ValidarSePuedeEliminar(cuentasAdministradoras: 1));
	}

	[Fact]
	public void ValidarSePuedeEliminar_un_administrador_con_otro_disponible_no_lanza()
	{
		var usuario = new UsuarioBuilder().ConRol(Rol.Admin.Descripcion).Build();

		Should.NotThrow(() => usuario.ValidarSePuedeEliminar(cuentasAdministradoras: 2));
	}

	[Fact]
	public void ValidarSePuedeEliminar_una_cuenta_sin_rol_administrador_no_lanza_aunque_no_quede_ninguno()
	{
		// El conteo de administradores sólo importa si esta cuenta es una de ellas.
		var usuario = new UsuarioBuilder().ConRol(Rol.Docente.Descripcion).Build();

		Should.NotThrow(() => usuario.ValidarSePuedeEliminar(cuentasAdministradoras: 1));
	}
	#endregion
}
