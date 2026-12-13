using Domain.Shared;

namespace Domain.Catedras.Exceptions;

public class HorarioNoAsignadoException : Exception
{
	private const string ERROR = "El horario no se encuentra asignado a la cátedra.";


	public HorarioNoAsignadoException()
		: base(ERROR) { }
	public HorarioNoAsignadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public HorarioNoAsignadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
