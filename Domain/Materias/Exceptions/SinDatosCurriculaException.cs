using Domain.Shared;

namespace Domain.Materias.Exceptions;

public class SinDatosCurriculaException : Exception
{
	private const string ERROR = "Se debe especificar la currícula de la materia.";


	public SinDatosCurriculaException()
		: base(ERROR) { }
	public SinDatosCurriculaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SinDatosCurriculaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
