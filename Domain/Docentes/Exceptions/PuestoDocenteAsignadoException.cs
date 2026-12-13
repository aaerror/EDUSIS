using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PuestoDocenteAsignadoException : Exception
{
	private const string ERROR = "El puesto docente ya se encuentra activo y asignado al docente.";


	public PuestoDocenteAsignadoException() : base(ERROR) { }
	public PuestoDocenteAsignadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PuestoDocenteAsignadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}