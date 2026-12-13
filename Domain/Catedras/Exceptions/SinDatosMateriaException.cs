using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class SinDatosMateriaException : Exception
{
	private const string ERROR = "Materia sin especificar.";


	public SinDatosMateriaException()
		: base(ERROR) { }
	public SinDatosMateriaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosMateriaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
