using Domain.Shared;

namespace Domain.Curriculas.Exceptions;

public class CurriculaNoVigenteException : Exception
{
	private const string ERROR = "La currícula no se encuentra vigente.";


	public CurriculaNoVigenteException()
		: base(ERROR) { }
	public CurriculaNoVigenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CurriculaNoVigenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}