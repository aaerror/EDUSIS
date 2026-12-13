using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class PlanillaCerradaNoEliminableException : Exception
{
	private const string ERROR = "Una planilla cerrada es registro histórico y no se puede eliminar.";


	public PlanillaCerradaNoEliminableException()
		: base(ERROR) { }
	public PlanillaCerradaNoEliminableException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PlanillaCerradaNoEliminableException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
