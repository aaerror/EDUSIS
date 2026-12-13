using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class CargaHorariaInvalidaException : Exception
{
	private const string ERROR = "La carga horaria de la cátedra debe ser mayor a cero.";


	public CargaHorariaInvalidaException()
		: base(ERROR) { }
	public CargaHorariaInvalidaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargaHorariaInvalidaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
