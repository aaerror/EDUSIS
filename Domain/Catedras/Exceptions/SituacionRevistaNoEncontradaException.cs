using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class SituacionRevistaNoEncontradaException : Exception
{
	private const string ERROR = "La situación de revista no pertenece a la cátedra.";


	public SituacionRevistaNoEncontradaException()
		: base(ERROR) { }
	public SituacionRevistaNoEncontradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SituacionRevistaNoEncontradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
