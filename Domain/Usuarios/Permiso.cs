using Domain.Shared;

namespace Domain.Usuarios;

/// <summary>
/// Acción que el sistema puede autorizar. Es el vocabulario con el que la interfaz y los casos
/// de uso preguntan "¿puede hacer esto?", en lugar de preguntar por rol: así la política de
/// autorización vive en un solo lugar (<see cref="Rol"/>) y no se dispersa por cada pantalla.
/// </summary>
/// <remarks>
/// <para>
/// No se persiste: la atribución rol → permisos es código versionado, no datos. Por eso
/// <c>RolesConfiguration</c> ignora <see cref="Rol.Permisos"/>; si no, EF descubriría este tipo
/// como entidad al alcanzarlo desde la navegación y le reclamaría una tabla.
/// </para>
/// <para>
/// Varios nacieron de partir permisos que antes eran uno solo, porque los diagramas de
/// casos de uso reparten entre actores distintos lo que una sola atribución
/// concedía junto: <see cref="GestionarPreceptores"/> sale de <see cref="GestionarCursos"/>
/// —CU-04/05/06 son de Secretaría y CU-01/02/03 de Secretaría Académica—, y la emisión se parte
/// por conjunto de actores: <see cref="GenerarDocumentos"/> (CU-28, Secretaría),
/// <see cref="GenerarConstanciaEscolaridad"/> (CU-29, Secretaría y Preceptoría),
/// <see cref="GenerarDocumentosAsistencia"/> (CU-30, Preceptoría),
/// <see cref="GenerarDocumentosAcademicos"/> (CU-31/32/33, Secretaría Académica),
/// <see cref="GenerarReportes"/> (CU-34, Secretaría), <see cref="GenerarReportesDeCursada"/>
/// (CU-35/36, Preceptoría) y <see cref="GenerarReportesAcademicos"/> (CU-37/38, Secretaría
/// Académica). La granularidad llega hasta donde hay un conjunto de actores distinto y no más.
/// </para>
/// </remarks>
public class Permiso : Enumeration
{
	public static readonly Permiso GestionarDocentes = new(1, "Gestionar docentes");
	public static readonly Permiso GestionarAlumnos = new(2, "Gestionar alumnos");
	public static readonly Permiso GestionarCursos = new(3, "Gestionar cursos");
	public static readonly Permiso GestionarCurriculas = new(4, "Gestionar currículas");
	public static readonly Permiso GestionarCatedras = new(5, "Gestionar cátedras");
	public static readonly Permiso InscribirCursantes = new(6, "Inscribir cursantes");
	public static readonly Permiso CargarCalificaciones = new(7, "Cargar calificaciones");
	public static readonly Permiso TomarAsistencia = new(8, "Tomar asistencia");
	public static readonly Permiso AdministrarUsuarios = new(9, "Administrar usuarios");
	public static readonly Permiso AsignarRoles = new(10, "Asignar roles");
	public static readonly Permiso GenerarDocumentos = new(11, "Generar documentos");
	public static readonly Permiso GenerarReportes = new(12, "Generar reportes");
	public static readonly Permiso GestionarPreceptores = new(13, "Gestionar preceptores");
	public static readonly Permiso GenerarDocumentosAsistencia = new(14, "Generar documentos de asistencia");
	public static readonly Permiso GenerarReportesDeCursada = new(15, "Generar reportes de cursada");
	// Aprobar o rechazar una licencia. Se separa de GestionarDocentes, que sigue cubriendo la
	// carga, la edición y la baja de la solicitud: quien la registra no es quien la decide.
	public static readonly Permiso ResolverLicencias = new(16, "Resolver licencias");
	// Las licencias que PlazoLegal marca de resolución académica (exámenes, estudio encomendado,
	// otras causas) las decide sólo Secretaría Académica.
	public static readonly Permiso ResolverLicenciasAcademicas = new(17, "Resolver licencias académicas");
	public static readonly Permiso GenerarConstanciaEscolaridad = new(18, "Generar constancia de escolaridad");
	public static readonly Permiso GenerarDocumentosAcademicos = new(19, "Generar documentos académicos");
	public static readonly Permiso GenerarReportesAcademicos = new(20, "Generar reportes académicos");


	#region CONSTRUCTOR
	private Permiso()
		: base() { }

	private Permiso(int id, string descripcion)
		: base(id, descripcion) { }
	#endregion
}
