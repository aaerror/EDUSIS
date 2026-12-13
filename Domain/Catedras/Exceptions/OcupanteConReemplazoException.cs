using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class OcupanteConReemplazoException : Exception
{
	private const string ERROR = "Un cargo titular o interino no reemplaza a otra designación.";


	public OcupanteConReemplazoException()
		: base(ERROR) { }
	public OcupanteConReemplazoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public OcupanteConReemplazoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
