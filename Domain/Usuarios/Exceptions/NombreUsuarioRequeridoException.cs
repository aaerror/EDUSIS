using Domain.Shared;

namespace Domain.Usuarios.Exceptions;

public class NombreUsuarioRequeridoException : Exception
{
	private const string ERROR = "Se debe asignar un nombre de usuario.";


	public NombreUsuarioRequeridoException()
		: base(ERROR) { }

	public NombreUsuarioRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public NombreUsuarioRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
