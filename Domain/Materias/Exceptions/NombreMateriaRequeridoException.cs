using Domain.Shared;

namespace Domain.Materias.Exceptions;

public class NombreMateriaRequeridoException : Exception
{
	private const string ERROR = "Se debe especificar el nombre de la materia.";


	public NombreMateriaRequeridoException()
		: base(ERROR) { }

	public NombreMateriaRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }

	public NombreMateriaRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
