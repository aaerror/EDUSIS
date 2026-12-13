using Domain.Shared;

namespace Core.ServicioCatedras.Exceptions;

public class CatedraNoEncontradaException : Exception
{
	private const string ERROR = "No se encontró la cátedra.";


	public CatedraNoEncontradaException()
		: base(ERROR) { }
	public CatedraNoEncontradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CatedraNoEncontradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
