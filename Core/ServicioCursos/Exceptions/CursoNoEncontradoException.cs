using Domain.Shared;

namespace Core.ServicioCursos.Exceptions;

public class CursoNoEncontradoException : Exception
{
	private const string ERROR = "No se encontró el curso.";


	public CursoNoEncontradoException()
		: base(ERROR) { }
	public CursoNoEncontradoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public CursoNoEncontradoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
