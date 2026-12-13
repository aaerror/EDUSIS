using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class ObservacionExtensaException : Exception
{
	private const string ERROR = "La observación no debe exceder 140 caracteres.";


	public ObservacionExtensaException()
		: base(ERROR) { }
	public ObservacionExtensaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public ObservacionExtensaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
