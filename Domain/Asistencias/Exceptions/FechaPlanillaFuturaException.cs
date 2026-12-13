using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class FechaPlanillaFuturaException : Exception
{
	private const string ERROR = "La fecha de la planilla no puede ser posterior a hoy.";


	public FechaPlanillaFuturaException()
		: base(ERROR) { }
	public FechaPlanillaFuturaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public FechaPlanillaFuturaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
