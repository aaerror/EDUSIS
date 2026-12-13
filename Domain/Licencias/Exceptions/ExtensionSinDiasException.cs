using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class ExtensionSinDiasException : Exception
{
	private const string ERROR = "Se debe especificar la cantidad de días que se quiere extender la licencia.";


	public ExtensionSinDiasException()
		: base(ERROR) { }

	public ExtensionSinDiasException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public ExtensionSinDiasException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
