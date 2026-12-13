using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class CuilNoCorrespondeAlDocumentoException : Exception
{
	private const string ERROR = "El CUIL del docente no corresponde a su número de documento.";


	public CuilNoCorrespondeAlDocumentoException() : base(ERROR) { }
	public CuilNoCorrespondeAlDocumentoException(string cuil)
		: base(DetalleDeExcepcion.Componer(ERROR, "CUIL", cuil)) { }
	public CuilNoCorrespondeAlDocumentoException(string cuil, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "CUIL", cuil), exception) { }
}
