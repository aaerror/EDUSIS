using Core.ServicioAutenticaciones.DTOs.Responses;
using Core.ServicioAutenticaciones.Exceptions;
using Core.ServicioDocentes.Exceptions;
using Core.ServicioUsuarios.Exceptions;
using Core.ServicioSeguridad;
using Core.ServicioUsuarios.DTOs.Requests;
using Core.Shared;
using Domain.Docentes;
using Domain.Usuarios;
using Domain.Shared;
using Microsoft.Extensions.Logging;
using Core.Shared.Seguridad;

namespace Core.ServicioUsuarios;

internal class ServicioUsuario : IServicio, IServicioUsuario
{
	private readonly ILogger<ServicioUsuario> _logger;
	private readonly IUnitOfWork _unitOfWork;
	private readonly IServicioSeguridad _servicioSeguridad;
	private readonly ISesionActual _sesion;


	public ServicioUsuario(ILogger<ServicioUsuario> logger, IUnitOfWork unitOfWork, IServicioSeguridad servicioSeguridad, ISesionActual sesion)
	{
		_sesion = sesion;
		_logger = logger;
		_unitOfWork = unitOfWork;
		_servicioSeguridad = servicioSeguridad;
	}

	/// <summary>
	/// Todas las cuentas del sistema con su docente y sus roles, ordenadas por nombre.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Lectura sin guarda de permiso, como el resto de las lecturas de <c>Core</c>, aunque la única
	/// pantalla que la consume exige <c>AdministrarUsuarios</c> para abrirse. La asimetría con las
	/// consultas de impacto de borrado es deliberada: aquéllas existen sólo para servir a su borrado,
	/// ésta es el listado de una pantalla y cae del lado de las ~30 lecturas abiertas.
	/// </para>
	/// <para>
	/// Resuelve el docente de cada cuenta de a uno. Es N+1 y está asumido: el padrón de usuarios del
	/// sistema tiene el tamaño del plantel docente con cuenta, no el de la matrícula. Si alguna vez
	/// crece, lo que corresponde es un método de repositorio que haga el join, no un bucle más rápido
	/// acá — las consultas con tipos de EF van en <c>Infrastructure/Repository/</c>.
	/// </para>
	/// </remarks>
	/// <summary>
	/// Los cargos vigentes del docente, separados por coma. Sale de <c>Puestos</c> y no de la
	/// propiedad singular <c>Puesto</c>, que nunca se asignaba y dejaba a todos "sin puesto".
	/// </summary>
	private static string DescribirPuestos(Docente? docente)
	{
		var posiciones = docente?.PuestoDocentesAsignados()
								 .Select(x => x.Posicion.ToString())
								 .ToList();

		return posiciones is { Count: > 0 }
			? string.Join(", ", posiciones)
			: "Sin puesto docente asignado";
	}

	public async Task<IReadOnlyCollection<UsuarioResponse>> ListarUsuariosAsync()
	{
		try
		{
			var usuarios = await _unitOfWork.Usuarios.BuscarTodosAsync();
			var respuestas = new List<UsuarioResponse>();

			foreach (var usuario in usuarios)
			{
				var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(usuario.DocenteID);

				respuestas.Add(new UsuarioResponse(
					usuario.Id,
					usuario.DocenteID,
					usuario.Username,
					docente is not null ? docente.DatosPersonales.NombreCompleto() : "(legajo inexistente)",
					DescribirPuestos(docente),
					usuario.Roles.Select(x => x.Id).ToList()));
			}

			return respuestas.OrderBy(x => x.NombreCompleto).ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<UsuarioResponse> BuscarUsuarioPorIDAsync(UsuarioIDRequest request)
	{
		try
		{
			var usuario = await _unitOfWork.Usuarios.BuscarPorIDAsync(request.UsuarioID);
			if (usuario is null)
			{
				throw new UsuarioNoEncontradoException();
			}

			var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(usuario.DocenteID);

			return new UsuarioResponse(usuario.Id,
									   docente.Id,
									   usuario.Username,
									   docente.DatosPersonales.NombreCompleto(),
									   DescribirPuestos(docente),
									   // Roles reales del usuario, no los "Basic"/"Custom" que devolvía hardcodeado:
									   // son el insumo de la autorización (ver Core.Shared.Seguridad.ISesionActual) y
									   // Viajan como Id, no como descripción (ver UsuarioResponse). Los carga el Include de
									   // UsuarioRepository.Consulta(), que BuscarPorIDAsync usa por la clase base.
									   usuario.Roles.Select(x => x.Id).ToList());
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task RegistrarUsuarioAsync(RegistrarUsuarioRequest request)
	{
		_sesion.Exigir(Permiso.AdministrarUsuarios);

		if (request is null)
		{
			throw new ArgumentNullException(nameof(request), "Datos incompletos para registrar el usuario.");
		}

		try
		{
			_logger.LogInformation($"Generando usuario para el docente {request.DocenteID}...");
			var existeUsuario = await _unitOfWork.Usuarios.ExisteUsuarioDelDocenteAsync(request.DocenteID);
			if (existeUsuario)
			{
				throw new UsuarioDeDocenteDuplicadoException();
			}

			// Sin esta guarda, un Id inexistente terminaba en NullReferenceException sobre
			// docente.DatosPersonales, y se le podía crear una cuenta a un desafectado, que no puede
			// ingresar al sistema. El nombre de usuario es el email del momento del alta y queda como
			// identificador propio: un cambio posterior del email no lo toca.
			var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(request.DocenteID);
			if (docente is null)
			{
				throw new DocenteNoEncontradoException(nameof(request.DocenteID));
			}

			if (!docente.Activo)
			{
				throw new Domain.Docentes.Exceptions.DocenteInactivoException();
			}

			var dni = docente.DatosPersonales.Documento;
			var email = docente.Email;

			/*if (_unitOfWork.Usuarios.EsEmailInvalido(request.Email))
			{
				throw new ArgumentException("El nombre de usuario ya se encuentra en uso.", nameof(request.Email));
			}

			if (_unitOfWork.Usuarios.ExisteUsuarioDelDocente(request.DocenteID))
			{
				throw new ArgumentException("El docente ya cuenta con un usuario en el sistema.", nameof(request.DocenteID));
			}*/

			var passwordHashed = _servicioSeguridad.HashPassword(dni);
			var salt = passwordHashed.GetValueOrDefault("salt");
			var hash = passwordHashed.GetValueOrDefault("hash");

			/*char[] delimiter = { ':' };
			string[] split = saltAndHash.Split(delimiter);*/

			// El rol que el request trae SE USA. Con
			// `new Usuario(request.DocenteID, email, salt, hash)` —el constructor sin roles— el
			// rol se descartaría en silencio: todo usuario nacería sin un solo permiso y entraba
			// al sistema con el menú entero apagado. Ver RegistrarUsuarioRequest.
			//
			// Se usa el constructor con roles y no AgregarRol() después, por el mismo motivo que el
			// seeder: AgregarRol resolvía por descripción, y además así el usuario nunca existe en un
			// estado intermedio sin rol.
			var rol = Rol.DesdeId(request.RolID);
			var usuario = new Usuario(request.DocenteID, email, salt, hash, new List<Rol> { rol });

			await _unitOfWork.Usuarios.AgregarAsync(usuario);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Usuario creado correctamente con rol {rol.Descripcion}.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task SolicitarAccesoAsync(SolicitarAccesoRequest request)
	{
		try
		{
			var esValido = await _unitOfWork.Docentes.ExisteDocenteConLegajoAsync(request.DocenteID, request.Legajo);
			if (!esValido)
			{
				throw new DatosDelDocenteInvalidosException();
			}

			var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(request.DocenteID);
			var dni = docente.DatosPersonales.Documento;

			_logger.LogInformation($"Creando acceso para el docente {request.DocenteID}...");
			var passwordHashed = _servicioSeguridad.HashPassword(dni);
			var salt = passwordHashed.GetValueOrDefault("salt");
			var hash = passwordHashed.GetValueOrDefault("hash");

			var existeUsuario = await _unitOfWork.Usuarios.ExisteUsuarioDelDocenteAsync(request.DocenteID);
			if (existeUsuario)
			{
				_logger.LogInformation($"Reestableciendo acceso para el docente {request.DocenteID}...");
				var usuario = await _unitOfWork.Usuarios.BuscarPorDocenteAsync(request.DocenteID);

				usuario.CambiarPassword(salt, hash);

				_unitOfWork.Usuarios.Modificar(usuario);
			}
			else
			{
				_logger.LogInformation($"Creando acceso para el docente {request.DocenteID}...");

				var usuario = new Usuario(docente.Id, docente.Email, salt, hash);

				await _unitOfWork.Usuarios.AgregarAsync(usuario);
			}

			await _unitOfWork.GuardarCambiosAsync();
			_logger.LogInformation("Acceso creado correctamente...");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task RestablecerAccesoAsync(RestablecerAccesoRequest request)
	{
		_sesion.Exigir(Permiso.AdministrarUsuarios);

		if (request is null)
		{
			throw new ArgumentNullException(nameof(request), "Datos incompletos para restablecer la clave de identidad del usuario.");
		}

		try
		{
			_logger.LogInformation($"Restableciendo el acceso del usuario {request.UsuarioID}...");

			// UsuarioNoEncontrado y no CredencialesInvalidas: quien pide es un administrador desde la
			// pantalla de Usuarios, no alguien sin sesión tanteando cuentas desde el login, así que
			// nombrar el caso no permite enumerar usuarios.
			var usuario = await _unitOfWork.Usuarios.BuscarPorIDAsync(request.UsuarioID);
			if (usuario is null)
			{
				throw new UsuarioNoEncontradoException();
			}

			var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(usuario.DocenteID);
			if (docente is null)
			{
				throw new DocenteNoEncontradoException();
			}

			// La misma clave con la que nace la cuenta (RegistrarUsuarioAsync) y con la que la
			// recrea SolicitarAccesoAsync: el documento. Restablecer al legajo dejaba tres caminos
			// con dos claves iniciales distintas.
			var passwordHashed = _servicioSeguridad.HashPassword(docente.DatosPersonales.Documento);

			var salt = passwordHashed.GetValueOrDefault("salt");
			var hash = passwordHashed.GetValueOrDefault("hash");

			usuario.CambiarPassword(salt, hash);

			_unitOfWork.Usuarios.Modificar(usuario);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Acceso restablecido...");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task AsignarRolAsync(ActualizarRolRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.AsignarRoles);

			var usuario = await _unitOfWork.Usuarios.BuscarPorIDAsync(request.UsuarioID);
			if (usuario is null)
			{
				throw new UsuarioNoEncontradoException();
			}

			usuario.AgregarRol(request.RolID);

			_unitOfWork.Usuarios.Modificar(usuario);
			await _unitOfWork.GuardarCambiosAsync();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task QuitarRolAsync(ActualizarRolRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.AsignarRoles);

			var usuario = await _unitOfWork.Usuarios.BuscarPorIDAsync(request.UsuarioID);
			if (usuario is null)
			{
				throw new UsuarioNoEncontradoException();
			}

			usuario.QuitarRol(request.RolID);

			_unitOfWork.Usuarios.Modificar(usuario);
			await _unitOfWork.GuardarCambiosAsync();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
}
