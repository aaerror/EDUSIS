using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class DocenteSinCargoException : Exception
{
	private const string ERROR = "El docente no tiene un cargo en la materia.";


	public DocenteSinCargoException()
		: base(ERROR) { }
	public DocenteSinCargoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteSinCargoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}