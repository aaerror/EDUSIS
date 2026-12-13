using Domain.Shared;

namespace Domain.Catedras.Horarios.Exceptions;

public class DuracionHoraCatedraException : Exception
{
	private const string ERROR = "Duración de hora cátedra inválida.";


	public DuracionHoraCatedraException()
		: base(ERROR) { }
	public DuracionHoraCatedraException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DuracionHoraCatedraException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}