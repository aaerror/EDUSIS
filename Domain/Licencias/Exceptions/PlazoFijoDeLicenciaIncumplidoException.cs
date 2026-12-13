using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class PlazoFijoDeLicenciaIncumplidoException : Exception
{
	private const string ERROR = "La cantidad de días no coincide con la que fija la norma para este tipo de licencia.";


	public PlazoFijoDeLicenciaIncumplidoException() : base(ERROR) { }
	public PlazoFijoDeLicenciaIncumplidoException(PlazoLegal plazo)
		: base($"{ERROR} {plazo.Denominacion} ({plazo.Norma}) corresponde a {plazo.Dias} {plazo.Computo.Unidad()}.") { }
	public PlazoFijoDeLicenciaIncumplidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public PlazoFijoDeLicenciaIncumplidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
