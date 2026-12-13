using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class SinDatosCursanteException : Exception
{
	private const string ERROR = "Cursante sin especificar.";


	public SinDatosCursanteException()
		: base(ERROR) { }
	public SinDatosCursanteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosCursanteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
