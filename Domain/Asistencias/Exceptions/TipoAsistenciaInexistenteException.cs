using Domain.Shared;

namespace Domain.Asistencias.Exceptions;

public class TipoAsistenciaInexistenteException : Exception
{
	private const string ERROR = "El tipo de asistencia indicado no existe.";


	public TipoAsistenciaInexistenteException() : base(ERROR) { }
	public TipoAsistenciaInexistenteException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public TipoAsistenciaInexistenteException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
