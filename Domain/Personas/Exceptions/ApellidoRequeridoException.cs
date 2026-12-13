using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class ApellidoRequeridoException : Exception
{
	private const string ERROR = "Se debe ingresar el apellido.";


	public ApellidoRequeridoException() : base(ERROR) { }
	public ApellidoRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public ApellidoRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
