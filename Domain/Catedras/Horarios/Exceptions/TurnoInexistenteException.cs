using Domain.Shared;

namespace Domain.Catedras.Horarios.Exceptions;

public class TurnoInexistenteException : Exception
{
	private const string ERROR = "El turno indicado no existe.";


	public TurnoInexistenteException() : base(ERROR) { }
	public TurnoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public TurnoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
