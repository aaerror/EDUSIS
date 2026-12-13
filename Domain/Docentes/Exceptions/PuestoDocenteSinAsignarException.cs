using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PuestoDocenteSinAsignarException : Exception
{
	private const string ERROR = "El puesto docente no se encuentra asignado al docente.";


	public PuestoDocenteSinAsignarException() : base(ERROR) { }
	public PuestoDocenteSinAsignarException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PuestoDocenteSinAsignarException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}