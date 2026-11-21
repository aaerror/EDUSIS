namespace Domain.Docentes.Exceptions;

public class AltaActivaFinalizadaException : Exception
{
	private const string ERROR = "Un puesto activo debe estar en ejercicio: su fecha de fin no puede ser anterior a hoy.";


	public AltaActivaFinalizadaException() : base(ERROR) { }
	public AltaActivaFinalizadaException(string parametro)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}")) { }
	public AltaActivaFinalizadaException(string parametro, Exception exception)
		: base(string.Format($"{ERROR}. Parámetro: {parametro}"), exception) { }
}
