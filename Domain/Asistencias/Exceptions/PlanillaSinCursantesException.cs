using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class PlanillaSinCursantesException : Exception
{
	private const string ERROR = "La planilla debe contener al menos un cursante.";


	public PlanillaSinCursantesException()
		: base(ERROR) { }
	public PlanillaSinCursantesException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PlanillaSinCursantesException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
