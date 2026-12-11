namespace Core.ServicioMaterias.Exceptions;

/// <summary>
/// Alguna cátedra de la materia tiene designaciones, vigentes o históricas, y no se puede quitar
/// del diseño curricular: borrar la cátedra borra en cascada la situación de revista del docente.
/// </summary>
public class MateriaConDocentesDesignadosException : Exception
{
	private const string ERROR = "No se puede quitar una materia que tiene docentes designados en sus cátedras.";


	public MateriaConDocentesDesignadosException() : base(ERROR) { }
}
