using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class TardanzaSinMinutosException : Exception
{
	private const string ERROR = "La tardanza debe tener una duración mayor a cero.";


	public TardanzaSinMinutosException()
		: base(ERROR) { }
	public TardanzaSinMinutosException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public TardanzaSinMinutosException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
