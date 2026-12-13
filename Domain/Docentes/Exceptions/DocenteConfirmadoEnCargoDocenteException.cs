using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class DocenteConfirmadoEnCargoDocenteException : Exception
{
	private const string ERROR = "El docente ya se encuentra confirmado en el cargo docente.";


	public DocenteConfirmadoEnCargoDocenteException() : base(ERROR) { }
	public DocenteConfirmadoEnCargoDocenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteConfirmadoEnCargoDocenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}