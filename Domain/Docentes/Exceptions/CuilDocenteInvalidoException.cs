using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class CuilDocenteInvalidoException : Exception
{
	private const string ERROR = "El CUIL del docente no tiene un formato válido.";


	public CuilDocenteInvalidoException() : base(ERROR) { }
	public CuilDocenteInvalidoException(string cuil)
		: base(DetalleDeExcepcion.Componer(ERROR, "CUIL", cuil)) { }
	public CuilDocenteInvalidoException(string cuil, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "CUIL", cuil), exception) { }
}
