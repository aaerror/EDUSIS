using Domain.Asistencias;

namespace Core.ServicioAsistencias;

/// <summary>Tipos de asistencia, con el nombre que viaja en los DTOs.</summary>
public static class TiposDeAsistencia
{
	public const string Presente = nameof(TipoAsistencia.Presente);
	public const string Ausencia = nameof(TipoAsistencia.Ausencia);
	public const string Inasistencia = nameof(TipoAsistencia.Inasistencia);
	public const string Tardanza = nameof(TipoAsistencia.Tardanza);

	/// <summary>Si el tipo cuenta como falta del alumno: ausencia o inasistencia.</summary>
	internal static bool EsFalta(TipoAsistencia tipo) =>
		tipo is TipoAsistencia.Ausencia or TipoAsistencia.Inasistencia;
}
