using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class AltaActivaConInicioFuturoException : Exception
{
	private const string ERROR = "Un puesto que inicia después de hoy se da de alta como pendiente y se activa al tomar posesión.";


	public AltaActivaConInicioFuturoException() : base(ERROR) { }
	public AltaActivaConInicioFuturoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public AltaActivaConInicioFuturoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
