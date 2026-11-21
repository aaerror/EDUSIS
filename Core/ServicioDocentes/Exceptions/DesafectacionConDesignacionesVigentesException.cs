namespace Core.ServicioDocentes.Exceptions;

public class DesafectacionConDesignacionesVigentesException : Exception
{
	private const string ERROR = "El docente tiene designaciones vigentes en cátedras y no se puede desafectar: la cátedra quedaría sin ocupante sin pasar por sus reglas. Hay que finalizar o reemplazar esas designaciones antes.";


	public DesafectacionConDesignacionesVigentesException() : base(ERROR) { }
}
