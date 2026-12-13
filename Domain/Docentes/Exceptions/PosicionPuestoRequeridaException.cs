using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class PosicionPuestoRequeridaException : Exception
{
	private const string ERROR = "Debe ingresar la posición del cargo docente.";


	public PosicionPuestoRequeridaException() : base(ERROR) { }
	public PosicionPuestoRequeridaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PosicionPuestoRequeridaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
