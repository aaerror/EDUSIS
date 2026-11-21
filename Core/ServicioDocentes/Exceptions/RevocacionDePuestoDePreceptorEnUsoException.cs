namespace Core.ServicioDocentes.Exceptions;

public class RevocacionDePuestoDePreceptorEnUsoException : Exception
{
	private const string ERROR = "No se puede revocar el puesto de Preceptor: el docente está a cargo de una o más divisiones. Hay que asignarles otro preceptor antes.";


	public RevocacionDePuestoDePreceptorEnUsoException() : base(ERROR) { }
}
