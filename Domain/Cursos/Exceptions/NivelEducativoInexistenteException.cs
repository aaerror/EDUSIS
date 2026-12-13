using Domain.Shared;

namespace Domain.Cursos.Exceptions;

public class NivelEducativoInexistenteException : Exception
{
	private const string ERROR = "El nivel educativo indicado no existe.";


	public NivelEducativoInexistenteException() : base(ERROR) { }
	public NivelEducativoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public NivelEducativoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
