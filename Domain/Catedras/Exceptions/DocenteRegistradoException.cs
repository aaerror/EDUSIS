using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class DocenteRegistradoException : Exception
{
	private const string ERROR = "El docente ya tiene un cargo vigente en la cátedra.";


	public DocenteRegistradoException()
		: base(ERROR) { }
	public DocenteRegistradoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteRegistradoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
