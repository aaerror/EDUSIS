using Domain.Shared;

namespace Domain.Catedras.Horarios.Exceptions;

public class DiaNoHabilException : Exception
{
	private const string ERROR = "El horario debe asignarse a un día hábil (lunes a viernes).";


	public DiaNoHabilException() : base(ERROR) { }
	public DiaNoHabilException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DiaNoHabilException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
