namespace Core.ServicioMaterias.DTOs.Responses;

/// <summary>
/// Qué destruiría quitar la materia del diseño curricular, y si se puede quitar en absoluto. Lo
/// consume el diálogo de confirmación.
/// </summary>
/// <remarks>
/// <para>
/// <c>Calificaciones</c> y <c>Designaciones</c> son los motivos del rechazo
/// (<c>MateriaConCalificacionesException</c>, <c>MateriaConDocentesDesignadosException</c>): se
/// informan para que la pantalla diga por qué no se puede, en lugar de ofrecer una confirmación que el
/// caso de uso va a rechazar.
/// </para>
/// <para>
/// <c>Catedras</c> es lo que el borrado se lleva cuando sí procede: las cátedras sin designaciones,
/// que limpia <c>MateriaEliminadaEventHandler</c>. Las cifras salen de las mismas consultas que usa el
/// borrado, para que el diálogo no informe una cosa y el borrado haga otra.
/// </para>
/// </remarks>
public record ImpactoEliminacionMateriaResponse(
	int Catedras,
	int Designaciones,
	int Calificaciones)
{
	/// <summary>La materia tiene calificaciones o docentes designados y el borrado se rechaza.</summary>
	public bool EstaBloqueada => Calificaciones > 0 || Designaciones > 0;
}
