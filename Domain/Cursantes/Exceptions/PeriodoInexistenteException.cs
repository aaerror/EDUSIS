using Domain.Shared;

namespace Domain.Cursantes.Exceptions;

public class PeriodoInexistenteException : Exception
{
	private const string ERROR = "El período de calificación indicado no existe.";


	public PeriodoInexistenteException() : base(ERROR) { }
	public PeriodoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PeriodoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
