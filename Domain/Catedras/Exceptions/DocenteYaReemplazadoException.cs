using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class DocenteYaReemplazadoException : Exception
{
	private const string ERROR = "El docente ya tiene una suplencia vigente.";


	public DocenteYaReemplazadoException()
		: base(ERROR) { }
	public DocenteYaReemplazadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteYaReemplazadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
