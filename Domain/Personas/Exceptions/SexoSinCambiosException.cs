using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class SexoSinCambiosException : Exception
{
	private const string ERROR = "El sexo ingresado es igual al registrado.";


	public SexoSinCambiosException() : base(ERROR) { }
	public SexoSinCambiosException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public SexoSinCambiosException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
