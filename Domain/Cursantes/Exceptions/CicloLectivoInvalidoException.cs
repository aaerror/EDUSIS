using Domain.Shared;

namespace Domain.Cursantes.Exceptions;

public class CicloLectivoInvalidoException : Exception
{
	private const string ERROR = "El ciclo lectivo debe ser un año de 4 dígitos (por ejemplo, 2026).";


	public CicloLectivoInvalidoException() : base(ERROR) { }
	public CicloLectivoInvalidoException(string cicloLectivo)
		: base(DetalleDeExcepcion.Componer(ERROR, "Ciclo lectivo", cicloLectivo)) { }
	public CicloLectivoInvalidoException(string cicloLectivo, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Ciclo lectivo", cicloLectivo), exception) { }
}
