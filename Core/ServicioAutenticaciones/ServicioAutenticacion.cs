using Core.ServicioAutenticaciones.DTOs.Requests;
using Core.ServicioAutenticaciones.Exceptions;
using Core.ServicioAutenticaciones.DTOs.Responses;
using Core.ServicioSeguridad;
using Core.ServicioUsuarios.DTOs.Requests;
using Core.ServicioUsuarios;
using Core.Shared;
using Domain.Shared;
using Microsoft.Extensions.Logging;

namespace Core.ServicioAutenticaciones;

internal class ServicioAutenticacion : IServicio, IServicioAutenticacion
{
	private readonly ILogger _logger;
	private readonly IUnitOfWork _unitOfWork;
	private readonly IServicioSeguridad _servicioSeguridad;
	private readonly IServicioUsuario _servicioUsuario;


	public ServicioAutenticacion(ILogger<ServicioAutenticacion> logger, IUnitOfWork unitOfWork, IServicioSeguridad servicioSeguridad, IServicioUsuario servicioUsuario)
	{
		_logger = logger;
		_unitOfWork = unitOfWork;
		_servicioSeguridad = servicioSeguridad;
		_servicioUsuario = servicioUsuario;
	}

	public async Task<UsuarioResponse> Login(LoginRequest request)
	{
		string salt = string.Empty;
		string hash = string.Empty;

		if (request is null)
		{
			throw new ArgumentNullException(nameof(request), "Datos incompletos para acceder al sistema.");
		}

		try
		{
			_logger.LogInformation($"Realizando ingreso al sistema del usuario...");

			var usuario = await _unitOfWork.Usuarios.BuscarPorUsernameAsync(request.Usuario);
			if (usuario is null)
			{
				throw new CredencialesInvalidasException();
			}

			//_unitOfWork.Usuarios.RecuperarDatosAcceso(request.Email, out salt, out hash);
			var esAccesoValido = _servicioSeguridad.ValidatePassword(request.Clave, usuario.PasswordSalt, usuario.PasswordHash);
			if (!esAccesoValido)
			{
				throw new CredencialesInvalidasException();
			}

			// Desafectar no toca el agregado Usuario: el corte de acceso se decide acá, con la
			// contraseña ya validada para no exponer qué usuarios existen.
			var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(usuario.DocenteID);
			if (docente is not null && !docente.Activo)
			{
				throw new AccesoDeDocenteInactivoException();
			}

			var response = await _servicioUsuario.BuscarUsuarioPorIDAsync(new UsuarioIDRequest(usuario.Id));

			return response;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
}