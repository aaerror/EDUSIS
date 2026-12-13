using Domain.Shared;

namespace Core.ServicioAlumnos.Exceptions;

public class AlumnoNoEncontradoException : Exception
{
	private const string ERROR = "No se encontró el alumno.";


	public AlumnoNoEncontradoException()
		: base(ERROR) { }
	public AlumnoNoEncontradoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public AlumnoNoEncontradoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
