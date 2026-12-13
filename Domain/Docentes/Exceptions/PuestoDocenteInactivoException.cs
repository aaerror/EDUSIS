using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PuestoDocenteInactivoException : Exception
{
	private const string ERROR = "El puesto docente no se encuentra activo.";


	public PuestoDocenteInactivoException() : base(ERROR) { }
	public PuestoDocenteInactivoException(string motivo)
		: base(DetalleDeExcepcion.Componer(ERROR, "Motivo", motivo)) { }
	public PuestoDocenteInactivoException(string motivo, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Motivo", motivo), exception) { }
}
