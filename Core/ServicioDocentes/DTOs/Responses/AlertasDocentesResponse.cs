namespace Core.ServicioDocentes.DTOs.Responses;

/// <summary>
/// Situaciones del personal docente activo que alguien tiene que atender. Cada alerta es el
/// conjunto de docentes afectados: su tamaño es el conteo, y la pantalla filtra el índice con él.
/// </summary>
/// <remarks>
/// Los umbrales viajan con la respuesta para que la pantalla los nombre ("en los próximos 7 días")
/// sin leer las constantes del dominio.
/// </remarks>
public record AlertasDocentesResponse(
	IReadOnlyCollection<Guid> PuestosPendientesDeActivar,
	IReadOnlyCollection<Guid> PuestosPendientesAFuturo,
	IReadOnlyCollection<Guid> LicenciasVencidas,
	IReadOnlyCollection<Guid> LicenciasPorVencer,
	IReadOnlyCollection<Guid> SinPuesto,
	IReadOnlyCollection<Guid> ProximosAJubilarse,
	int DiasDeAvisoDeVencimiento,
	int MesesDeAvisoDeJubilacion);
