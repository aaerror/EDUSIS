namespace Domain.Asistencias.Exceptions;

public class TipoAsistenciaInexistenteException : Exception
{
	private const string ERROR = "El tipo de asistencia indicado no existe.";


	public TipoAsistenciaInexistenteException() : base(ERROR) { }
	public TipoAsistenciaInexistenteException(string parametro)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}")) { }
	public TipoAsistenciaInexistenteException(string parametro, Exception exception)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}"), exception) { }
}
