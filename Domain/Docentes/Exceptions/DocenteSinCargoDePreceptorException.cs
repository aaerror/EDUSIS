namespace Domain.Docentes.Exceptions;

public class DocenteSinCargoDePreceptorException : Exception
{
	private const string ERROR = "El docente no ejerce un puesto de Preceptor: sólo puede quedar a cargo de una división con ese cargo activo y vigente";


	public DocenteSinCargoDePreceptorException() : base($"{ERROR}.") { }
	public DocenteSinCargoDePreceptorException(string legajo)
		: base(string.Format($"{ERROR}. Legajo: {legajo}")) { }
	public DocenteSinCargoDePreceptorException(string legajo, Exception exception)
		: base(string.Format($"{ERROR}. Legajo: {legajo}"), exception) { }
}
