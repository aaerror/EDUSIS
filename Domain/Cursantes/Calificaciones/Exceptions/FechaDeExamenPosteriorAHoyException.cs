using Domain.Shared;

namespace Domain.Cursantes.Calificaciones.Exceptions;

public class FechaDeExamenPosteriorAHoyException : Exception
{
	private const string ERROR = "La fecha del examen no puede ser posterior a la fecha de registro en sistema.";


	public FechaDeExamenPosteriorAHoyException()
		: base(ERROR) { }
	public FechaDeExamenPosteriorAHoyException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public FechaDeExamenPosteriorAHoyException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
