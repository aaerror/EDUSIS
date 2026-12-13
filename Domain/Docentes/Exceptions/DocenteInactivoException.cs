using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class DocenteInactivoException : Exception
{
	private const string ERROR = "El docente se encuentra inactivo.";


	public DocenteInactivoException() : base(ERROR) { }
	public DocenteInactivoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteInactivoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}