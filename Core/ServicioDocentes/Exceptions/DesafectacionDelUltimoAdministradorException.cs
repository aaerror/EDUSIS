namespace Core.ServicioDocentes.Exceptions;

public class DesafectacionDelUltimoAdministradorException : Exception
{
	private const string ERROR = "El docente tiene la única cuenta con rol Administrador y no se puede desafectar: un docente desafectado no ingresa al sistema, y nadie podría administrar usuarios ni roles. Hay que darle el rol Administrador a otra cuenta antes.";


	public DesafectacionDelUltimoAdministradorException() : base(ERROR) { }
}
