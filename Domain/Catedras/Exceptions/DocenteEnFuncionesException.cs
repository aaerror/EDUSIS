using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class DocenteEnFuncionesException : Exception
{
	private const string ERROR = "El docente ya se encuentra como docente de aula.";


	public DocenteEnFuncionesException()
		: base(ERROR) { }
	public DocenteEnFuncionesException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteEnFuncionesException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}