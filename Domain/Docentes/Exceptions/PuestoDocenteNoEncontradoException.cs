using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PuestoDocenteNoEncontradoException : Exception
{
	private const string ERROR = "El puesto docente no se encuentra asignado al docente.";


	public PuestoDocenteNoEncontradoException() : base(ERROR) { }
	public PuestoDocenteNoEncontradoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PuestoDocenteNoEncontradoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}