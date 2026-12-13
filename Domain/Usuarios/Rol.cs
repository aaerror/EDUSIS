using Domain.Shared;
using Domain.Usuarios.Exceptions;

namespace Domain.Usuarios;

/// <summary>
/// Rol con el que un usuario entra al sistema. Los cuatro primeros son una jerarquía
/// administrativa; <see cref="Preceptoria"/> y <see cref="SecretariaAcademica"/> son los dos
/// actores que faltaban para que el catálogo se corresponda con los diagramas de casos de uso.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Preceptoría no es Docente.</strong> El dominio ya conocía la figura como puesto de
/// trabajo (<c>Domain.Docentes.Puestos.Posicion.Preceptor</c>) y <c>Division</c> modela su cargo,
/// pero <c>Posicion</c> es un dato de legajo y no concede un solo permiso: son dos modelos de
/// "quién es esta persona" —el laboral, persistido, y el de seguridad, código versionado— y
/// seguirán separados. Lo que un docente puede hacer lo decide su <see cref="Rol"/> en esta tabla,
/// nunca su <c>Posicion</c>: que <see cref="Docente"/> tenga hoy <see cref="Permiso.TomarAsistencia"/>
/// es atribución de esta tabla, y un docente con puesto de preceptor que entrara con otro rol no la
/// tendría. El puesto sigue sin conceder un solo permiso.
/// </para>
/// <para>
/// <see cref="Direccion"/> se conserva aunque ningún diagrama lo tenga como actor: es un rol de
/// supervisión previsto para más adelante. Mantiene exactamente el alcance que tenía antes de
/// partir los permisos, por eso suma <see cref="Permiso.GestionarPreceptores"/>, que salió de
/// <see cref="Permiso.GestionarCursos"/>, que ya tenía.
/// </para>
/// </remarks>
public class Rol : Enumeration
{
	public static readonly Rol Admin = new(1, "Administrador");
	public static readonly Rol Direccion = new(2, "Dirección");
	public static readonly Rol Docente = new(3, "Docente");
	public static readonly Rol Secretaria = new(4, "Secretaría");
	public static readonly Rol Preceptoria = new(5, "Preceptoría");
	public static readonly Rol SecretariaAcademica = new(6, "Secretaría Académica");

	/// <summary>Resuelve el rol del catálogo por su <see cref="Enumeration.Id"/>.</summary>
	/// <remarks>
	/// No se delega en <c>Enumeration.FromValue</c>: su <c>InvalidOperationException</c> lleva un
	/// mensaje en inglés que la UI mostraría tal cual, y un Id fuera del catálogo es una regla del
	/// dominio —sin esto daría un usuario con cero permisos—, no un error de programación.
	/// </remarks>
	public static Rol DesdeId(int rolID) =>
		GetAll<Rol>().FirstOrDefault(rol => rol.Id == rolID)
			?? throw new RolInexistenteException(rolID.ToString());

	/// <summary>Resuelve el rol del catálogo por su descripción. Ver <see cref="DesdeId"/>.</summary>
	public static Rol DesdeDescripcion(string descripcion) =>
		GetAll<Rol>().FirstOrDefault(rol => rol.Descripcion == descripcion)
			?? throw new RolInexistenteException(descripcion);

	/// <summary>
	/// Atribución rol → permisos, indexada por <see cref="Enumeration.Id"/> y NO por instancia.
	/// EF materializa los roles de <c>usuario_rol</c> con el constructor privado sin parámetros,
	/// así que un rol que viene de la base no es la instancia estática: es otro objeto con el
	/// mismo Id. Resolver por Id hace que ambos caminos —el singleton y el materializado—
	/// respondan los mismos permisos; guardarlos como estado de instancia haría que la
	/// autorización negara todo en silencio para cualquier usuario leído de la base.
	/// </summary>
	private static readonly IReadOnlyDictionary<int, Permiso[]> PERMISOS = new Dictionary<int, Permiso[]>
	{
		[Admin.Id] = new[]
		{
			Permiso.GestionarDocentes,
			Permiso.GestionarAlumnos,
			Permiso.GestionarCursos,
			Permiso.GestionarPreceptores,
			Permiso.GestionarCurriculas,
			Permiso.GestionarCatedras,
			Permiso.InscribirCursantes,
			Permiso.CargarCalificaciones,
			Permiso.TomarAsistencia,
			Permiso.AdministrarUsuarios,
			Permiso.AsignarRoles,
			Permiso.GenerarDocumentos,
			Permiso.GenerarConstanciaEscolaridad,
			Permiso.GenerarDocumentosAsistencia,
			Permiso.GenerarDocumentosAcademicos,
			Permiso.GenerarReportes,
			Permiso.GenerarReportesDeCursada,
			Permiso.GenerarReportesAcademicos,
			Permiso.ResolverLicencias,
			Permiso.ResolverLicenciasAcademicas
		},
		// ResolverLicencias por decisión de negocio: Dirección decide las licencias del personal,
		// salvo las de resolución académica, que son de Secretaría Académica en exclusiva.
		[Direccion.Id] = new[]
		{
			Permiso.GestionarDocentes,
			Permiso.GestionarAlumnos,
			Permiso.GestionarCursos,
			Permiso.GestionarPreceptores,
			Permiso.GestionarCurriculas,
			Permiso.GestionarCatedras,
			Permiso.InscribirCursantes,
			Permiso.CargarCalificaciones,
			Permiso.TomarAsistencia,
			Permiso.ResolverLicencias
		},
		// Encargado de Secretaría: CU-04/05/06 (preceptores), CU-28 (certificado de alumno
		// regular), CU-29 (constancia de escolaridad) y CU-34 (reporte de matrículas).
		// GestionarDocentes y GestionarAlumnos no realizan ningún caso del diagrama —el alta de
		// legajos no está modelada como caso de uso— y se conservan porque son las dos únicas
		// secciones del menú que este rol ya sabía abrir.
		[Secretaria.Id] = new[]
		{
			Permiso.GestionarDocentes,
			Permiso.GestionarAlumnos,
			Permiso.GestionarPreceptores,
			Permiso.GenerarDocumentos,
			Permiso.GenerarConstanciaEscolaridad,
			Permiso.GenerarReportes
		},
		// Encargado de Secretaría Académica: CU-01/02/03 (divisiones), CU-07 a CU-11 (cursantes),
		// CU-17 a CU-27 (cátedras y horarios), CU-31/32/33 (documentos) y CU-37/38 (reportes).
		// Sin GestionarCurriculas: ningún caso del diagrama diseña la currícula, y las consultas
		// que necesita para llegar a las cátedras no exigen permiso.
		//
		// Los dos permisos de licencias son decisión de negocio, no salen del diagrama: resuelve
		// todas las licencias y es la única que resuelve las académicas. Sin GestionarDocentes:
		// decide la solicitud pero no la carga, la edita ni la borra.
		[SecretariaAcademica.Id] = new[]
		{
			Permiso.GestionarCursos,
			Permiso.GestionarCatedras,
			Permiso.InscribirCursantes,
			Permiso.GenerarDocumentosAcademicos,
			Permiso.GenerarReportesAcademicos,
			Permiso.ResolverLicencias,
			Permiso.ResolverLicenciasAcademicas
		},
		// Encargado de Preceptoría: CU-12 a CU-16 (planillas y toma de asistencia), CU-29
		// (constancia de escolaridad, compartido con Secretaría), CU-30 (certificado de
		// asistencia), CU-35/36 (reportes de cursada) y CU-39 (registrar calificación). CU-26
		// —consultar horarios, compartido con Secretaría Académica— es una consulta y no exige
		// permiso.
		//
		// CargarCalificaciones realiza CU-39 / RF-39. Ninguno de los tres diagramas modelaba
		// registrar una nota —sólo la leen, en CU-33 (boletín) y CU-36 (reporte)— y el óvalo de
		// CU-39 todavía no está dibujado en el diagrama de Preceptoría. Que la cargue Preceptoría es una decisión de
		// negocio: la planilla de notas la confecciona el docente y la transcribe Preceptoría,
		// que es quien tiene el curso a cargo. Docente la conserva, de modo que el permiso
		// queda compartido y no movido.
		[Preceptoria.Id] = new[]
		{
			Permiso.TomarAsistencia,
			Permiso.CargarCalificaciones,
			Permiso.GenerarConstanciaEscolaridad,
			Permiso.GenerarDocumentosAsistencia,
			Permiso.GenerarReportesDeCursada
		},
		// Docente tiene CRUD total sobre lo académico: todos los permisos MENOS AdministrarUsuarios,
		// AsignarRoles y los dos de resolver licencias. Es una decisión de negocio y NO sale de los
		// diagramas —Docente no es actor de ninguno de los tres—, así que ninguna de sus
		// atribuciones se deriva de los diagramas de casos de uso.
		//
		// AdministrarUsuarios y AsignarRoles son el límite deliberado: sin el primero no crea
		// cuentas y sin el segundo no puede ampliarse sus propios permisos ni los de nadie. Eso es
		// lo que lo mantiene distinto de Admin y lo que mantiene el RBAC gobernable; conceder
		// cualquiera de las dos vuelve el rol equivalente al administrador y esta tabla, decorativa.
		//
		// Sin ResolverLicencias ni ResolverLicenciasAcademicas: las licencias las deciden Dirección
		// y Secretaría Académica, y un docente no puede aprobarse la propia.
		//
		// Consecuencia que conviene tener presente al leer las pruebas: Secretaria y
		// Preceptoria son subconjuntos de los permisos de Docente; Direccion y
		// SecretariaAcademica ya no, por los de licencias. Las pruebas negativas de los otros roles
		// siguen valiendo —fijan qué NO puede cada uno—.
		[Docente.Id] = new[]
		{
			Permiso.GestionarDocentes,
			Permiso.GestionarAlumnos,
			Permiso.GestionarCursos,
			Permiso.GestionarPreceptores,
			Permiso.GestionarCurriculas,
			Permiso.GestionarCatedras,
			Permiso.InscribirCursantes,
			Permiso.CargarCalificaciones,
			Permiso.TomarAsistencia,
			Permiso.GenerarDocumentos,
			Permiso.GenerarConstanciaEscolaridad,
			Permiso.GenerarDocumentosAsistencia,
			Permiso.GenerarDocumentosAcademicos,
			Permiso.GenerarReportes,
			Permiso.GenerarReportesDeCursada,
			Permiso.GenerarReportesAcademicos
		}
	};


	#region CONSTRUCTOR
	private Rol()
		: base() { }

	private Rol(int value, string displayName)
		: base(value, displayName) { }
	#endregion

	/// <summary>
	/// Permisos del rol. Vacío —y no excepción— para un Id desconocido: un rol que la base
	/// tenga y el código no, no debe habilitar nada.
	/// </summary>
	public IReadOnlyCollection<Permiso> Permisos =>
		PERMISOS.TryGetValue(Id, out var permisos) ? permisos : Array.Empty<Permiso>();

	public bool Tiene(Permiso unPermiso) =>
		Permisos.Contains(unPermiso);
}
