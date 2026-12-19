using Domain.Cursantes;

namespace Domain.Curriculas;

/// <summary>
/// Decide con qué currícula se cursó un ciclo lectivo, entre todas las del curso.
/// </summary>
/// <remarks>
/// No es la vigente hoy: una nota referencia a la materia de la currícula con la que se cursó, así
/// que leer un ciclo con otra currícula oculta sus notas. Es una regla entre varias currículas y por
/// eso no puede vivir en <see cref="Curricula"/>.
/// </remarks>
public static class CurriculaDelCiclo
{
	/// <summary>
	/// La que rigió más días del ciclo; a igual cantidad, la más reciente. Con la última en regir, un
	/// plan registrado en diciembre se quedaría con un año que se cursó entero con el anterior.
	/// </summary>
	/// <returns>
	/// Si ninguna rigió en el ciclo, la primera posterior: es la situación de un ciclo anterior al uso
	/// del sistema. <c>null</c> si tampoco la hay.
	/// </returns>
	public static Curricula? Elegir(IEnumerable<Curricula> curriculasDelCurso, CicloLectivo ciclo)
	{
		var curriculas = curriculasDelCurso.ToList();

		var delCiclo = curriculas
			.Where(x => x.DiasEnCiclo(ciclo) > 0)
			.OrderByDescending(x => x.DiasEnCiclo(ciclo))
			.ThenByDescending(x => x.Periodo.FechaInicio)
			.FirstOrDefault();

		return delCiclo ?? curriculas
			.Where(x => x.Periodo.FechaInicio.Year > ciclo.Año)
			.OrderBy(x => x.Periodo.FechaInicio)
			.FirstOrDefault();
	}
}
