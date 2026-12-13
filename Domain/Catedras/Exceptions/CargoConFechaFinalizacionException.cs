using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class CargoConFechaFinalizacionException : Exception
{
	private const string ERROR = "El cargo tiene fecha de finalización.";


	public CargoConFechaFinalizacionException()
		: base(ERROR) { }
	public CargoConFechaFinalizacionException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoConFechaFinalizacionException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}