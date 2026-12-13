using Domain.Shared;

namespace Domain.Docentes.Exceptions;

public class FechaAltaDocenteFuturaException : Exception
{
	private const string ERROR = "La fecha de alta del docente no puede ser posterior al día de hoy.";


	public FechaAltaDocenteFuturaException() : base(ERROR) { }
	public FechaAltaDocenteFuturaException(string fecha)
		: base(DetalleDeExcepcion.Componer(ERROR, "Fecha", fecha)) { }
	public FechaAltaDocenteFuturaException(string fecha, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Fecha", fecha), exception) { }
}
