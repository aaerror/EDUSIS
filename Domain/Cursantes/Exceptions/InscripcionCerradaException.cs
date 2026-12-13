using Domain.Shared;

namespace Domain.Cursantes.Exceptions;

public class InscripcionCerradaException : Exception
{
	private const string ERROR = "La inscripción ya está cerrada y no admite cambios.";


	public InscripcionCerradaException()
		: base(ERROR) { }
	public InscripcionCerradaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public InscripcionCerradaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
