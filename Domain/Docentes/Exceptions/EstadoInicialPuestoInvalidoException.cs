using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class EstadoInicialPuestoInvalidoException : Exception
{
	private const string ERROR = "Un puesto docente sólo puede darse de alta como pendiente o activo.";


	public EstadoInicialPuestoInvalidoException() : base(ERROR) { }
	public EstadoInicialPuestoInvalidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public EstadoInicialPuestoInvalidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
