using Domain.Shared;

namespace Core.ServicioUsuarios.Exceptions;

public class UsuarioNoEncontradoException : Exception
{
	private const string ERROR = "No se encontró el usuario.";


	public UsuarioNoEncontradoException()
		: base(ERROR) { }
	public UsuarioNoEncontradoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public UsuarioNoEncontradoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
