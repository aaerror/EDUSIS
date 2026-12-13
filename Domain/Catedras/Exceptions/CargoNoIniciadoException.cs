using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class CargoNoIniciadoException : Exception
{
	private const string ERROR = "El cargo docente no ha iniciado.";

	public CargoNoIniciadoException()
		: base(ERROR) { }
	public CargoNoIniciadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoNoIniciadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}