using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class SexoInexistenteException : Exception
{
	private const string ERROR = "El sexo indicado no existe.";


	public SexoInexistenteException() : base(ERROR) { }
	public SexoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SexoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
