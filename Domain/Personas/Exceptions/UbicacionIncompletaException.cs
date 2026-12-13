using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class UbicacionIncompletaException : Exception
{
	private const string ERROR = "La ubicación posee datos incompletos.";


	public UbicacionIncompletaException()
		: base(ERROR) { }

	public UbicacionIncompletaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public UbicacionIncompletaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
