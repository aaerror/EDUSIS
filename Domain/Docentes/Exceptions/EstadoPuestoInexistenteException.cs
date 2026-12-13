using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class EstadoPuestoInexistenteException : Exception
{
	private const string ERROR = "El estado de puesto docente indicado no existe.";


	public EstadoPuestoInexistenteException() : base(ERROR) { }
	public EstadoPuestoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public EstadoPuestoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
