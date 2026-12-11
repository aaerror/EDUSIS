namespace Core.ServicioMaterias.Exceptions;

/// <summary>
/// La materia tiene calificaciones registradas, de cualquier ciclo lectivo, y no se puede quitar
/// del diseño curricular: son parte de la trayectoria de los alumnos.
/// </summary>
public class MateriaConCalificacionesException : Exception
{
	private const string ERROR = "No se puede quitar una materia que ya tiene calificaciones registradas.";


	public MateriaConCalificacionesException() : base(ERROR) { }
}
