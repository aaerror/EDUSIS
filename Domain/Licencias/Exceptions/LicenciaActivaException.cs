using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class LicenciaActivaException : Exception
{
	private const string ERROR = "La licencia se encuentra activa.";


	public LicenciaActivaException()
		: base(ERROR) { }

	public LicenciaActivaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public LicenciaActivaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}