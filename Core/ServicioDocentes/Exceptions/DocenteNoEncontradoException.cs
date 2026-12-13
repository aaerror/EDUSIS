using Domain.Shared;

namespace Core.ServicioDocentes.Exceptions;

public class DocenteNoEncontradoException : Exception
{
	private const string ERROR = "No se encontró el docente.";


	public DocenteNoEncontradoException()
		: base(ERROR) { }
	public DocenteNoEncontradoException(string parametro)
		: base(ERROR) { this.AdjuntarParametro(parametro); }
	public DocenteNoEncontradoException(string parametro, Exception exception)
		: base(ERROR, exception) { this.AdjuntarParametro(parametro); }
}
