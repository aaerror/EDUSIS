using Domain.Shared;

namespace Domain.Licencias.Exceptions;

public class TopeDeLargoTratamientoExcedidoException : Exception
{
	private const string ERROR = "Con esta licencia el docente supera los 730 días de enfermedad de largo tratamiento (Ley 4356, art. 3); el acumulado se reinicia tras tres años sin esta licencia.";


	public TopeDeLargoTratamientoExcedidoException() : base(ERROR) { }
	public TopeDeLargoTratamientoExcedidoException(int diasYaTomados)
		: base($"{ERROR} Ya tiene {diasYaTomados} días acumulados.") { }
	public TopeDeLargoTratamientoExcedidoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public TopeDeLargoTratamientoExcedidoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
