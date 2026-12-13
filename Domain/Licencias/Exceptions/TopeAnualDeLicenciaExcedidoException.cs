using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class TopeAnualDeLicenciaExcedidoException : Exception
{
	private const string ERROR = "Con esta licencia el docente supera los días por año que fija la norma para este tipo de licencia.";


	public TopeAnualDeLicenciaExcedidoException() : base(ERROR) { }
	public TopeAnualDeLicenciaExcedidoException(PlazoLegal plazo, int anio)
		: base($"{ERROR} {plazo.Denominacion} ({plazo.Norma}) admite hasta {plazo.TopeAnual} {plazo.Computo.Unidad()} en {anio}.") { }
	public TopeAnualDeLicenciaExcedidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public TopeAnualDeLicenciaExcedidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
