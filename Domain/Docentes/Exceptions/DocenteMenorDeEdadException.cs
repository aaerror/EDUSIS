using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class DocenteMenorDeEdadException : Exception
{
	private const string ERROR = "El docente no cumplió la mayoría de edad.";


	public DocenteMenorDeEdadException() : base(ERROR) { }
	public DocenteMenorDeEdadException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteMenorDeEdadException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}