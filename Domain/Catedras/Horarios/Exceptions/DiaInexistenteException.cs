using Domain.Shared;

namespace Domain.Catedras.Horarios.Exceptions;

public class DiaInexistenteException : Exception
{
	private const string ERROR = "El día de la semana indicado no existe.";


	public DiaInexistenteException() : base(ERROR) { }
	public DiaInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DiaInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
