using Domain.Shared;

namespace Domain.Materias.Exceptions;

public class CargaHorariaInvalidaException : Exception
{
	private const string ERROR = "La materia debe tener al menos una hora cátedra.";


	public CargaHorariaInvalidaException()
		: base(ERROR) { }
	public CargaHorariaInvalidaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CargaHorariaInvalidaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
