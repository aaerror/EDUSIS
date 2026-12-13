using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class SinDatosPreceptorException : Exception
{
	private const string ERROR = "Preceptor sin especificar.";


	public SinDatosPreceptorException()
		: base(ERROR) { }
	public SinDatosPreceptorException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosPreceptorException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
