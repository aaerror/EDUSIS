using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class SinDatosDocenteException : Exception
{
	private const string ERROR = "Se deben especificar los datos del docente.";


	public SinDatosDocenteException()
		: base(ERROR) { }

	public SinDatosDocenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public SinDatosDocenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
