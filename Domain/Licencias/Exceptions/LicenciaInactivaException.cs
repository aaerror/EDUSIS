using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class LicenciaInactivaException : Exception
{
	private const string ERROR = "La licencia se encuentra inactiva.";


	public LicenciaInactivaException() : base(ERROR) { }

	public LicenciaInactivaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public LicenciaInactivaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}