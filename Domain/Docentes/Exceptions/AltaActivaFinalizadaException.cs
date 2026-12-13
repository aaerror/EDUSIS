using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class AltaActivaFinalizadaException : Exception
{
	private const string ERROR = "Un puesto activo debe estar en ejercicio: su fecha de fin no puede ser anterior a hoy.";


	public AltaActivaFinalizadaException() : base(ERROR) { }
	public AltaActivaFinalizadaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public AltaActivaFinalizadaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
