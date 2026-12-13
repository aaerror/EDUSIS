using Domain.Shared;

namespace Core.ServicioCursantes.Exceptions;

public class CursanteNoEncontradoException : Exception
{
	private const string ERROR = "No se encontró la inscripción del cursante.";


	public CursanteNoEncontradoException()
		: base(ERROR) { }
	public CursanteNoEncontradoException(string cicloLectivo)
		: base(DetalleDeExcepcion.Componer(ERROR, "Ciclo lectivo", cicloLectivo)) { }
	public CursanteNoEncontradoException(string cicloLectivo, Exception exception)
		: base(DetalleDeExcepcion.Componer(ERROR, "Ciclo lectivo", cicloLectivo), exception) { }
}
