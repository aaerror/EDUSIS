using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class DocumentoInvalidoException : Exception
{
	private const string ERROR = "El DNI debe tener 7 u 8 dígitos, sin puntos ni espacios.";


	public DocumentoInvalidoException() : base(ERROR) { }
	public DocumentoInvalidoException(string documento)
		: base(DetalleDeExcepcion.Componer(ERROR, "DNI", documento)) { }
	public DocumentoInvalidoException(string documento, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "DNI", documento), exception) { }
}
