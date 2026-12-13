using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class LegajoDocenteInvalidoException : Exception
{
	private const string ERROR = "El legajo del docente debe tener 6 dígitos.";


	public LegajoDocenteInvalidoException() : base(ERROR) { }
	public LegajoDocenteInvalidoException(string legajo)
		: base(DetalleDeExcepcion.Componer(ERROR, "Legajo", legajo)) { }
	public LegajoDocenteInvalidoException(string legajo, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Legajo", legajo), exception) { }
}
