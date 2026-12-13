using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class PlanillaAbiertaException : Exception
{
	private const string ERROR = "La planilla está abierta.";


	public PlanillaAbiertaException()
		: base(ERROR) { }
	public PlanillaAbiertaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PlanillaAbiertaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
