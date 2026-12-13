using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class LicenciaIndefinidaException : Exception
{
	private const string ERROR = "La licencia no tiene una fecha de finalización prevista.";


	public LicenciaIndefinidaException()
		: base(ERROR) { }

	public LicenciaIndefinidaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public LicenciaIndefinidaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}