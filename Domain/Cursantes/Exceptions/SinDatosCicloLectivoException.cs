using Domain.Shared;

namespace Domain.Cursantes.Exceptions;

public class SinDatosCicloLectivoException : Exception
{
	private const string ERROR = "Ciclo lectivo sin especificar.";


	public SinDatosCicloLectivoException()
		: base(ERROR) { }
	public SinDatosCicloLectivoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosCicloLectivoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
