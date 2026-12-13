using Domain.Shared;

namespace Domain.Cursos.Exceptions;

public class GradoInexistenteException : Exception
{
	private const string ERROR = "El grado indicado no existe.";


	public GradoInexistenteException() : base(ERROR) { }
	public GradoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public GradoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
