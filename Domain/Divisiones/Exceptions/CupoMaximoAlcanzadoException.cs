using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class CupoMaximoAlcanzadoException : Exception
{
	private const string ERROR = "Se alcanzó el cupo máximo de alumnos de la división.";


	public CupoMaximoAlcanzadoException()
		: base(ERROR) { }
	public CupoMaximoAlcanzadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CupoMaximoAlcanzadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
