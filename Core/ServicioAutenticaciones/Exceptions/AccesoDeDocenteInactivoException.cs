namespace Core.ServicioAutenticaciones.Exceptions;

/// <summary>
/// El usuario pertenece a un docente desafectado: la baja institucional también corta el acceso.
/// </summary>
/// <remarks>
/// Se lanza <strong>después</strong> de validar la contraseña, nunca antes: así sólo la ve quien ya
/// probó tener las credenciales correctas, y no sirve para averiguar qué usuarios existen (la razón
/// por la que <see cref="CredencialesInvalidasException"/> no distingue sus dos causas).
/// </remarks>
public class AccesoDeDocenteInactivoException : Exception
{
	private const string ERROR = "El docente asociado a este usuario fue dado de baja: no puede ingresar al sistema.";


	public AccesoDeDocenteInactivoException() : base(ERROR) { }
}
