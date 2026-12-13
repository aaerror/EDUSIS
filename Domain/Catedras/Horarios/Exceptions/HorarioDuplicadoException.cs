using Domain.Shared;

namespace Domain.Catedras.Horarios.Exceptions;

public class HorarioDuplicadoException : Exception
{
	private const string ERROR = "El horario ya se encuentra asignado.";


	public HorarioDuplicadoException()
		: base(ERROR) { }
	public HorarioDuplicadoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public HorarioDuplicadoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
