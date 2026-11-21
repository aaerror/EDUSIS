namespace Core.ServicioDocentes.DTOs.Responses;

/// <summary>
/// Qué cierra la desafectación del docente, y qué la impide si algo la impide. Lo consume el diálogo
/// de confirmación de la pantalla de docentes.
/// </summary>
/// <param name="DesignacionesVigentes">Bloquea: la cátedra quedaría sin ocupante.</param>
/// <param name="DivisionesACargo">Bloquea: la división quedaría sin preceptor.</param>
/// <param name="EsElUltimoAdministrador">Bloquea: nadie podría administrar usuarios ni roles.</param>
/// <param name="LicenciasAprobadasSinIniciar">Bloquea: no hay reintegro que registrar.</param>
/// <param name="PuestosActivos">Se rescinden con la fecha de hoy.</param>
/// <param name="PuestosPendientes">Se eliminan: nunca entraron en vigencia.</param>
/// <param name="LicenciasPendientes">Se rechazan.</param>
/// <param name="LicenciasEnCurso">Se finalizan: hoy es el reintegro.</param>
public record ImpactoDesafectacionDocenteResponse(
	int DesignacionesVigentes,
	int DivisionesACargo,
	bool EsElUltimoAdministrador,
	int LicenciasAprobadasSinIniciar,
	int PuestosActivos,
	int PuestosPendientes,
	int LicenciasPendientes,
	int LicenciasEnCurso)
{
	/// <summary>
	/// La baja va a ser rechazada por <c>Core</c>. La pantalla lo usa para explicar qué hay que
	/// resolver antes, en lugar de ofrecer una confirmación condenada a fallar.
	/// </summary>
	public bool EstaBloqueado =>
		DesignacionesVigentes > 0 || DivisionesACargo > 0 || EsElUltimoAdministrador || LicenciasAprobadasSinIniciar > 0;

	/// <summary>La baja cierra algo más que el legajo.</summary>
	public bool TieneVinculos =>
		PuestosActivos > 0 || PuestosPendientes > 0 || LicenciasPendientes > 0 || LicenciasEnCurso > 0;
}
