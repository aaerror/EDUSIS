using Domain.Shared;

namespace Domain.Alumnos.Exceptions;

public class LegajoAlumnoInvalidoException : Exception
{
	private const string ERROR = "El legajo del alumno debe tener dos letras mayúsculas seguidas de 4 dígitos (por ejemplo, AL0001).";


	public LegajoAlumnoInvalidoException() : base(ERROR) { }
	public LegajoAlumnoInvalidoException(string legajo)
		: base(DetalleDeExcepcion.Componer(ERROR, "Legajo", legajo)) { }
	public LegajoAlumnoInvalidoException(string legajo, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Legajo", legajo), exception) { }
}
