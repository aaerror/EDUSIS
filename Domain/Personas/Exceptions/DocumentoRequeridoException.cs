using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class DocumentoRequeridoException : Exception
{
	private const string ERROR = "Se debe ingresar el DNI.";


	public DocumentoRequeridoException() : base(ERROR) { }
	public DocumentoRequeridoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocumentoRequeridoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
