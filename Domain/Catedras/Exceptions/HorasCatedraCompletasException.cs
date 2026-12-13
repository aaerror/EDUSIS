using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class HorasCatedraCompletasException : Exception
{
	private const string ERROR = "La cátedra ya tiene sus horas cátedra completas.";


	public HorasCatedraCompletasException()
		: base(ERROR) { }
	public HorasCatedraCompletasException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public HorasCatedraCompletasException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
