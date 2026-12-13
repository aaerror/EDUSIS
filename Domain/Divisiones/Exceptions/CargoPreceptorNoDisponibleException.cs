using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class CargoPreceptorNoDisponibleException : Exception
{
	private const string ERROR = "El cargo de preceptor no se encuentra disponible.";


	public CargoPreceptorNoDisponibleException()
		: base(ERROR) { }
	public CargoPreceptorNoDisponibleException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoPreceptorNoDisponibleException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}