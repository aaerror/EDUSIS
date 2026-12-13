using Domain.Shared;

namespace Domain.Cursantes.Exceptions;

public class SinDatosAlumnoException : Exception
{
	private const string ERROR = "Alumno sin especificar.";


	public SinDatosAlumnoException()
		: base(ERROR) { }
	public SinDatosAlumnoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosAlumnoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
