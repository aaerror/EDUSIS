using Domain.Shared;

namespace Core.Shared.Seguridad;

internal class PermisoDenegadoException : Exception
{
	private const string ERROR = "El usuario no tiene permiso para realizar esta operación.";


	public PermisoDenegadoException()
		: base(ERROR) { }
	public PermisoDenegadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PermisoDenegadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }

	/// <summary>
	/// El permiso que falta es lo que el usuario puede pedirle al administrador; el nombre del método
	/// es para el log.
	/// </summary>
	public PermisoDenegadoException(string operacion, string permisosRequeridos)
		: base(DetalleDeExcepcion.Componer(ERROR, "Requiere", permisosRequeridos)) { this.AdjuntarParametro(operacion); }
}
