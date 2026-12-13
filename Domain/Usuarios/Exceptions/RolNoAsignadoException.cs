using Domain.Shared;

namespace Domain.Usuarios.Exceptions;

public class RolNoAsignadoException : Exception
{
	private const string ERROR = "El rol no se encuentra asignado al usuario.";


	public RolNoAsignadoException()
		: base(ERROR) { }

	public RolNoAsignadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public RolNoAsignadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
