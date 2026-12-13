using Domain.Shared;

namespace Domain.Cursantes.Calificaciones.Exceptions;

public class NotaIncorrectaException : Exception
{
	private const string ERROR = "Nota inválida. La nota mínima es un uno (1) y la nota máxima es un diez (10).";


	public NotaIncorrectaException()
		: base(ERROR) { }
	public NotaIncorrectaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public NotaIncorrectaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}