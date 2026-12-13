using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class PlanillaCerradaException : Exception
{
	private const string ERROR = "La planilla está cerrada.";


	public PlanillaCerradaException()
		: base(ERROR) { }
	public PlanillaCerradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PlanillaCerradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
