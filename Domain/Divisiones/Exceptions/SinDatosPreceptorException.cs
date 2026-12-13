using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class SinDatosPreceptorException : Exception
{
	private const string ERROR = "Sin datos del preceptor.";


	public SinDatosPreceptorException()
		: base(ERROR) { }
	public SinDatosPreceptorException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosPreceptorException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}