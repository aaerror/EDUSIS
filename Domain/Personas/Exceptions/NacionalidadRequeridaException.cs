using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class NacionalidadRequeridaException : Exception
{
	private const string ERROR = "Se debe ingresar la nacionalidad.";


	public NacionalidadRequeridaException() : base(ERROR) { }
	public NacionalidadRequeridaException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public NacionalidadRequeridaException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
