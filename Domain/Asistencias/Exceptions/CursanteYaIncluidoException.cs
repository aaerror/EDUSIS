using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class CursanteYaIncluidoException : Exception
{
	private const string ERROR = "El cursante ya está incluido en la planilla.";


	public CursanteYaIncluidoException()
		: base(ERROR) { }
	public CursanteYaIncluidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CursanteYaIncluidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
