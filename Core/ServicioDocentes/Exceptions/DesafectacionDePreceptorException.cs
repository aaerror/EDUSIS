namespace Core.ServicioDocentes.Exceptions;

public class DesafectacionDePreceptorException : Exception
{
	private const string ERROR = "El docente está a cargo de una o más divisiones como preceptor y no se puede desafectar: la división quedaría sin preceptor sin que nadie lo decida. Hay que asignarle otro preceptor antes.";


	public DesafectacionDePreceptorException() : base(ERROR) { }
}
