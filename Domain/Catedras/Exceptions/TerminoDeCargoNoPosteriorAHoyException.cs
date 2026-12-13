using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class TerminoDeCargoNoPosteriorAHoyException : Exception
{
	private const string ERROR = "La fecha de finalización debe ser posterior al día de hoy.";


	public TerminoDeCargoNoPosteriorAHoyException()
		: base(ERROR) { }

	public TerminoDeCargoNoPosteriorAHoyException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public TerminoDeCargoNoPosteriorAHoyException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
