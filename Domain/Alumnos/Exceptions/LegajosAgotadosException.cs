using Domain.Shared;

namespace Domain.Alumnos.Exceptions;

public class LegajosAgotadosException : Exception
{
	private const string ERROR = "Se agotaron los legajos disponibles para los alumnos.";


	public LegajosAgotadosException()
		: base(ERROR) { }
	public LegajosAgotadosException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public LegajosAgotadosException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
