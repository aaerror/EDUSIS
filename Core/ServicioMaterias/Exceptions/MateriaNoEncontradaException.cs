using Domain.Shared;

namespace Core.ServicioMaterias.Exceptions;

public class MateriaNoEncontradaException : Exception
{
	private const string ERROR = "No se encontró la materia de la currícula.";


	public MateriaNoEncontradaException()
		: base(ERROR) { }
	public MateriaNoEncontradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public MateriaNoEncontradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
