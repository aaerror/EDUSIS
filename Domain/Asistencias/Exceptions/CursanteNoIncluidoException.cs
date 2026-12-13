using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class CursanteNoIncluidoException : Exception
{
	private const string ERROR = "El cursante no está incluido en la planilla.";


	public CursanteNoIncluidoException()
		: base(ERROR) { }
	public CursanteNoIncluidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CursanteNoIncluidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
