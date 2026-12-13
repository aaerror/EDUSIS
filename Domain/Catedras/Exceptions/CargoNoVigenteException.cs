using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class CargoNoVigenteException : Exception
{
	private const string ERROR = "El cargo no se encuentra vigente.";


	public CargoNoVigenteException()
		: base(ERROR) { }
	public CargoNoVigenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoNoVigenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}