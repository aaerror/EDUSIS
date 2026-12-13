using Domain.Shared;

namespace Domain.Divisiones.Exceptions;

public class DescripcionDivisionInvalidaException : Exception
{
	private const string ERROR = "La división del curso debe ser una letra.";


	public DescripcionDivisionInvalidaException()
		: base(ERROR) { }

	public DescripcionDivisionInvalidaException(string descripcion)
		: base(DetalleDeExcepcion.Componer(ERROR, "Ingresado", descripcion)) { }

	public DescripcionDivisionInvalidaException(string descripcion, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Ingresado", descripcion), exception) { }
}
