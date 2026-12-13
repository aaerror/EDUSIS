using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class TelefonoRequeridoException : Exception
{
	private const string ERROR = "Se debe ingresar el teléfono.";


	public TelefonoRequeridoException()
		: base(ERROR) { }

	public TelefonoRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public TelefonoRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
