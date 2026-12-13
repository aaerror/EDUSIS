using Domain.Shared;

namespace Core.ServicioLicencias.Exceptions;

public class LicenciaNoEncontradaException : Exception
{
	private const string ERROR = "No se encontró la licencia.";


	public LicenciaNoEncontradaException()
		: base(ERROR) { }
	public LicenciaNoEncontradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public LicenciaNoEncontradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
