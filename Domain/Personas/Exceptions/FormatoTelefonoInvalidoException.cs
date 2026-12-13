using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class FormatoTelefonoInvalidoException : Exception
{
	private const string ERROR = "El formato de teléfono es inválido.";


	public FormatoTelefonoInvalidoException()
		: base(ERROR) { }
	public FormatoTelefonoInvalidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public FormatoTelefonoInvalidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
