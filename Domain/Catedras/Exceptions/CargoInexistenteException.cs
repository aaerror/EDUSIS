using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class CargoInexistenteException : Exception
{
	private const string ERROR = "Cargo docente es inexistente.";


	public CargoInexistenteException()
		: base(ERROR) { }
	public CargoInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}