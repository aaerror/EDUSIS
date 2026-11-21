namespace Domain.Docentes.Exceptions;

public class DocenteSinCargoDeProfesorException : Exception
{
	private const string ERROR = "El docente no ejerce un puesto de Profesor: sólo se lo puede designar en una cátedra con ese cargo activo y vigente";


	public DocenteSinCargoDeProfesorException() : base($"{ERROR}.") { }
	public DocenteSinCargoDeProfesorException(string legajo)
		: base(string.Format($"{ERROR}. Legajo: {legajo}")) { }
	public DocenteSinCargoDeProfesorException(string legajo, Exception exception)
		: base(string.Format($"{ERROR}. Legajo: {legajo}"), exception) { }
}
