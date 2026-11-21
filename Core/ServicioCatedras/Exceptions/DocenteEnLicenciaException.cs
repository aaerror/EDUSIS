namespace Core.ServicioCatedras.Exceptions;

public class DocenteEnLicenciaException : Exception
{
	private const string ERROR = "El docente tiene una licencia en curso y no puede quedar en funciones: vuelve al aula cuando se registra su reintegro.";


	public DocenteEnLicenciaException() : base(ERROR) { }
}
