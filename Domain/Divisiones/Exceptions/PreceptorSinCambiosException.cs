using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class PreceptorSinCambiosException : Exception
{
	private const string ERROR = "El docente ya es el preceptor de la división.";


	public PreceptorSinCambiosException()
		: base(ERROR) { }
	public PreceptorSinCambiosException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PreceptorSinCambiosException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
