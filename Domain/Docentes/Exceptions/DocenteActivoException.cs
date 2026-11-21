namespace Domain.Docentes.Exceptions;

public class DocenteActivoException : Exception
{
	private const string ERROR = "El docente ya está en actividad: sólo se reactiva un docente desafectado.";


	public DocenteActivoException() : base(ERROR) { }
	public DocenteActivoException(string parametro)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}")) { }
	public DocenteActivoException(string parametro, Exception exception)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}"), exception) { }
}
