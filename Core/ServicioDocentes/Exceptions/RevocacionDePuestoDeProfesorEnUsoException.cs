namespace Core.ServicioDocentes.Exceptions;

public class RevocacionDePuestoDeProfesorEnUsoException : Exception
{
	private const string ERROR = "No se puede revocar el puesto de Profesor: el docente tiene designaciones vigentes en cátedras. Hay que finalizarlas o reemplazarlas antes.";


	public RevocacionDePuestoDeProfesorEnUsoException() : base(ERROR) { }
}
