using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class EmailRequeridoException : Exception
{
	private const string ERROR = "Se debe ingresar el email.";


	public EmailRequeridoException()
		: base(ERROR) { }

	public EmailRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public EmailRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
