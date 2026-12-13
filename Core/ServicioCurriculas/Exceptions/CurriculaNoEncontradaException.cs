using Domain.Shared;

namespace Core.ServicioCurriculas.Exceptions;

public class CurriculaNoEncontradaException : Exception
{
	private const string ERROR = "No se encontró la currícula del curso.";


	public CurriculaNoEncontradaException()
		: base(ERROR) { }
	public CurriculaNoEncontradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CurriculaNoEncontradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
