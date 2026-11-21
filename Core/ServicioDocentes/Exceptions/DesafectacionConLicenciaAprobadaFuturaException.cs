namespace Core.ServicioDocentes.Exceptions;

public class DesafectacionConLicenciaAprobadaFuturaException : Exception
{
	private const string ERROR = "El docente tiene una licencia aprobada que todavía no empezó y no se puede desafectar: una licencia aprobada sólo se cierra registrando el reintegro, y antes de su inicio no hay reintegro que registrar. La desafectación es posible desde el día en que la licencia comienza.";


	public DesafectacionConLicenciaAprobadaFuturaException() : base(ERROR) { }
}
