using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class DocenteEnEdadJubilatoriaException : Exception
{
	private const string ERROR = "El docente se encuentra en edad jubilatoria.";


	public DocenteEnEdadJubilatoriaException() : base(ERROR) { }
	public DocenteEnEdadJubilatoriaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteEnEdadJubilatoriaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}