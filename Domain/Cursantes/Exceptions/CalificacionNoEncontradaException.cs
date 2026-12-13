using Domain.Shared;

namespace Domain.Cursantes.Exceptions;

public class CalificacionNoEncontradaException : Exception
{
	private const string ERROR = "Calificación no encontrada.";


	public CalificacionNoEncontradaException()
		: base(ERROR) { }
	public CalificacionNoEncontradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CalificacionNoEncontradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
