using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class FormatoEmailInvalidoException : Exception
{
	private const string ERROR = "El formato de e-mail es inválido .";

	public FormatoEmailInvalidoException() : base(ERROR) { }
	public FormatoEmailInvalidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public FormatoEmailInvalidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}