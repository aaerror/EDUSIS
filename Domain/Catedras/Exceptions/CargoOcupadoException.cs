using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class CargoOcupadoException : Exception
{
	private const string ERROR = "El cargo ya se encuentra ocupado.";


	public CargoOcupadoException()
		: base(ERROR) { }
	public CargoOcupadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoOcupadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
