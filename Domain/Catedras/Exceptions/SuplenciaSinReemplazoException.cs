using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class SuplenciaSinReemplazoException : Exception
{
	private const string ERROR = "Una suplencia debe indicar a quién reemplaza.";


	public SuplenciaSinReemplazoException()
		: base(ERROR) { }
	public SuplenciaSinReemplazoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SuplenciaSinReemplazoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
