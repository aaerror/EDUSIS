using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class FechaDeInicioDeLicenciaFuturaException : Exception
{
	private const string ERROR = "La fecha de inicio de la licencia no puede ser posterior a la fecha de hoy.";


	public FechaDeInicioDeLicenciaFuturaException()
		: base(ERROR) { }

	public FechaDeInicioDeLicenciaFuturaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public FechaDeInicioDeLicenciaFuturaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
