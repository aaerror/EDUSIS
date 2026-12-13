using Domain.Shared;

namespace Domain.Alumnos.Exceptions;

public class AlumnoInactivoException : Exception
{
	private const string ERROR = "El alumno se encuentra inactivo.";


	public AlumnoInactivoException() : base(ERROR) { }
	public AlumnoInactivoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public AlumnoInactivoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}