using Domain.Shared;

namespace Domain.Personas.Exceptions;

public class FechaNacimientoFuturaException : Exception
{
	private const string ERROR = "La fecha de nacimiento no puede ser posterior a la fecha actual.";


	public FechaNacimientoFuturaException() : base(ERROR) { }
	public FechaNacimientoFuturaException(string fecha)
		: base(DetalleDeExcepcion.Componer(ERROR, "Fecha", fecha)) { }
	public FechaNacimientoFuturaException(string fecha, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Fecha", fecha), exception) { }
}
