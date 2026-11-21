using Core.ServicioAutenticaciones.Exceptions;
using EDUSIS.TestSupport.Fakes;
using Core.ServicioAutenticaciones;
using Core.ServicioAutenticaciones.DTOs.Requests;
using Core.UnitTests.Infraestructura;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioAutenticaciones;

/// <summary>
/// <see cref="IServicioAutenticacion"/>: <c>Login</c> valida credenciales contra el hash guardado
/// del usuario y delega el armado del perfil en <see cref="Core.ServicioUsuarios.IServicioUsuario"/>.
/// <c>Logout</c> se eliminó de <c>Core</c>: la sesión es responsabilidad de la presentación.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class ServicioAutenticacionTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioAutenticacion _servicio;

	public ServicioAutenticacionTests()
	{
		_servicio = _host.Resolver<IServicioAutenticacion>();
	}

	private Domain.Usuarios.Usuario SembrarUsuarioConClave(string username, string clave, bool desafectado = false)
	{
		var docente = new DocenteBuilder().Build();
		if (desafectado)
		{
			docente.Desafectar();
		}
		var credenciales = _host.Seguridad.HashPassword(clave);

		var usuario = new UsuarioBuilder()
			.ConDocente(docente.Id)
			.ConUsername(username)
			.ConPasswordSalt(credenciales["salt"])
			.ConPasswordHash(credenciales["hash"])
			.Build();

		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		_host.UnidadDeTrabajo.UsuariosFake.Sembrar(usuario);
		return usuario;
	}

	#region Login
	[Fact]
	public async Task Login_con_credenciales_validas_devuelve_el_perfil_del_usuario()
	{
		var usuario = SembrarUsuarioConClave("maria.gonzalez", "Secreta-123");

		var response = await _servicio.Login(new LoginRequest("maria.gonzalez", ClaveDePrueba.De("Secreta-123")));

		response.UsuarioID.ShouldBe(usuario.Id);
		response.DocenteID.ShouldBe(usuario.DocenteID);
		response.Usuario.ShouldBe("maria.gonzalez");
	}

	[Fact]
	public async Task Login_con_un_usuario_inexistente_lanza_CredencialesInvalidas()
	{
		await Should.ThrowAsync<CredencialesInvalidasException>(
			() => _servicio.Login(new LoginRequest("no.existe", ClaveDePrueba.De("cualquiera"))));
	}

	[Fact]
	public async Task Login_con_una_clave_incorrecta_lanza_CredencialesInvalidas()
	{
		SembrarUsuarioConClave("maria.gonzalez", "clave-correcta");

		await Should.ThrowAsync<CredencialesInvalidasException>(
			() => _servicio.Login(new LoginRequest("maria.gonzalez", ClaveDePrueba.De("clave-incorrecta"))));
	}

	/// <remarks>
	/// Regresión: desafectar al docente no tocaba su usuario y el acceso seguía abierto.
	/// </remarks>
	[Fact]
	public async Task Login_de_un_docente_desafectado_lanza_AccesoDeDocenteInactivo()
	{
		SembrarUsuarioConClave("maria.gonzalez", "Secreta-123", desafectado: true);

		await Should.ThrowAsync<AccesoDeDocenteInactivoException>(
			() => _servicio.Login(new LoginRequest("maria.gonzalez", ClaveDePrueba.De("Secreta-123"))));
	}

	/// <remarks>
	/// La baja sólo se revela a quien ya probó la contraseña correcta: con una incorrecta, la
	/// respuesta es la misma que para cualquier otro usuario, y no sirve para enumerar cuentas.
	/// </remarks>
	[Fact]
	public async Task Login_de_un_docente_desafectado_con_clave_incorrecta_lanza_CredencialesInvalidas()
	{
		SembrarUsuarioConClave("maria.gonzalez", "Secreta-123", desafectado: true);

		await Should.ThrowAsync<CredencialesInvalidasException>(
			() => _servicio.Login(new LoginRequest("maria.gonzalez", ClaveDePrueba.De("otra-clave"))));
	}
	#endregion
}
