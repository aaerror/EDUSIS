using Domain.Shared;

namespace Domain.Curriculas.Exceptions;

public class LimiteEspaciosCurricularesException : Exception
{
	private const string ERROR = "Se alcanzó el límite de espacios curriculares de la currícula.";


	public LimiteEspaciosCurricularesException()
		: base(ERROR) { }
	public LimiteEspaciosCurricularesException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public LimiteEspaciosCurricularesException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
