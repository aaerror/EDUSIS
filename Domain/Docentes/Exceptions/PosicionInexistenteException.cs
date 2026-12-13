using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PosicionInexistenteException : Exception
{
	private const string ERROR = "La posición de puesto docente indicada no existe.";


	public PosicionInexistenteException() : base(ERROR) { }
	public PosicionInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PosicionInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
