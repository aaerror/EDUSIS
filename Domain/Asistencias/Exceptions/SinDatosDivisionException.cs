using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class SinDatosDivisionException : Exception
{
	private const string ERROR = "División sin especificar.";


	public SinDatosDivisionException()
		: base(ERROR) { }
	public SinDatosDivisionException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosDivisionException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
