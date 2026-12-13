using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class SinDatosCursoException : Exception
{
	private const string ERROR = "Curso sin especificar.";


	public SinDatosCursoException()
		: base(ERROR) { }
	public SinDatosCursoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosCursoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
