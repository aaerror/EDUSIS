using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class RescisionPuestoNoActivoException : Exception
{
	private const string ERROR = "Sólo se puede rescindir un puesto docente activo; un puesto pendiente se elimina.";


	public RescisionPuestoNoActivoException() : base(ERROR) { }
	public RescisionPuestoNoActivoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public RescisionPuestoNoActivoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
