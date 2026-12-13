using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class CargoPreceptorDisponibleException : Exception
{
	private const string ERROR = "El cargo de preceptor se encuentra disponible.";


	public CargoPreceptorDisponibleException()
		: base(ERROR) { }
	public CargoPreceptorDisponibleException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargoPreceptorDisponibleException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}