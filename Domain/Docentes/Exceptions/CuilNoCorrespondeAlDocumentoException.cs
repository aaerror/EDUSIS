namespace Domain.Docentes.Exceptions;

public class CuilNoCorrespondeAlDocumentoException : Exception
{
	private const string ERROR = "El CUIL del docente no corresponde a su número de documento.";


	public CuilNoCorrespondeAlDocumentoException() : base(ERROR) { }
	public CuilNoCorrespondeAlDocumentoException(string parametro)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}")) { }
	public CuilNoCorrespondeAlDocumentoException(string parametro, Exception exception)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}"), exception) { }
}
