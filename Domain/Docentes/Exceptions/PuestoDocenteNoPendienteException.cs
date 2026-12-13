using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PuestoDocenteNoPendienteException : Exception
{
	private const string ERROR = "El puesto docente no se encuentra pendiente.";


	public PuestoDocenteNoPendienteException() : base(ERROR) { }
	public PuestoDocenteNoPendienteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PuestoDocenteNoPendienteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
