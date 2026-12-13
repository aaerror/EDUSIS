namespace Core.Shared.Personas.Exceptions;

/// <summary>
/// El email es único entre todas las personas, alumnos y docentes: el índice está en la tabla
/// <c>persona</c>, compartida por los dos módulos.
/// </summary>
public class EmailDuplicadoException : Exception
{
	private const string ERROR = "El email ya se encuentra registrado para otra persona.";


	public EmailDuplicadoException() : base(ERROR) { }
}
