using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class NombreRequeridoException : Exception
{
	private const string ERROR = "Se debe ingresar el nombre.";


	public NombreRequeridoException() : base(ERROR) { }
	public NombreRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public NombreRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
