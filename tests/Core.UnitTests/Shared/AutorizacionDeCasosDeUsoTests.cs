using Core.ServicioAlumnos;
using Core.ServicioAsistencias;
using Core.ServicioAutenticaciones;
using Core.ServicioCatedras;
using Core.ServicioCurriculas;
using Core.ServicioCursantes;
using Core.ServicioCursos;
using Core.ServicioDivisiones;
using Core.ServicioDocentes;
using Core.ServicioDocumentos;
using Core.ServicioLicencias;
using Core.ServicioMaterias;
using Core.ServicioReportes;
using Core.ServicioUsuarios;
using Core.Shared.Seguridad;
using Core.UnitTests.Infraestructura;
using Domain.Shared;
using Domain.Usuarios;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Fakes;
using Shouldly;
using Xunit;

namespace Core.UnitTests.Shared;

/// <summary>
/// Guardas de autorización de los casos de uso de escritura (plan RBAC, Fase 5, decisión #2:
/// "la interfaz guía y <c>Core</c> garantiza"). Cubre todos los permisos con un caso de uso
/// representativo de cada uno, los bordes de la sesión, y las dos decisiones de alcance que
/// conviene que estén afirmadas y no sólo escritas en el plan: las lecturas quedan abiertas y
/// el login no exige permiso.
/// </summary>
/// <remarks>
/// Todas las invocaciones pasan <c>null!</c> como <c>request</c> a propósito. La guarda es la
/// primera sentencia de cada caso de uso, así que con permiso faltante corta <strong>antes</strong>
/// de mirar el request: si alguien la moviera detrás de la validación de datos, estas pruebas
/// fallarían con <see cref="NullReferenceException"/> en lugar de
/// <c>PermisoDenegadoException</c>. Es decir, afirman la guarda y además su posición.
/// </remarks>
[Trait("Categoria", Categorias.Unidad)]
public class AutorizacionDeCasosDeUsoTests
{
	/// <summary>Host cuyos servicios reciben una sesión autenticada y sin ningún permiso.</summary>
	private static HostDeServicios HostSinPermisos() =>
		new(sesion: SesionDePrueba.SinPermisos());

	/// <summary>Host cuyos servicios reciben una sesión con exactamente los permisos indicados.</summary>
	private static HostDeServicios HostCon(params Permiso[] permisos) =>
		new(sesion: SesionDePrueba.Con(permisos));

	#region Un caso de uso por permiso
	[Fact]
	public async Task RegistrarDocenteAsync_sin_GestionarDocentes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().RegistrarDocenteAsync(null!));
	}

	[Fact]
	public async Task RegistrarAlumnoAsync_sin_GestionarAlumnos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioAlumno>().RegistrarAlumnoAsync(null!));
	}

	[Fact]
	public async Task EliminarAlumnoAsync_sin_GestionarAlumnos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioAlumno>().EliminarAlumnoAsync(null!));
	}

	/// <remarks>
	/// La <strong>única</strong> consulta de <c>Core</c> con guarda, contra la decisión de alcance que
	/// deja las lecturas abiertas. Existe sólo para servir al borrado del alumno y lo que
	/// devuelve es el volumen de la trayectoria académica de una persona; ninguna pantalla la usa para
	/// poblar un combo, que es el riesgo que motivó la excepción general. Se fija acá para que la
	/// asimetría sea deliberada y no parezca un descuido al lado de
	/// <see cref="Los_casos_de_uso_de_lectura_quedan_abiertos_a_proposito"/>.
	/// </remarks>
	[Fact]
	public async Task ConsultarImpactoEliminacionAsync_sin_GestionarAlumnos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioAlumno>().ConsultarImpactoEliminacionAsync(null!));
	}

	[Fact]
	public async Task RegistrarCurso_sin_GestionarCursos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCurso>().RegistrarCurso(null!));
	}

	[Fact]
	public async Task AgregarDivisionAsync_sin_GestionarCursos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDivision>().AgregarDivisionAsync(null!));
	}

	[Fact]
	public async Task ModificarPreceptorAsync_sin_GestionarPreceptores_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDivision>().ModificarPreceptorAsync(null!));
	}

	[Fact]
	public async Task GenerarCertificadoAsistenciaAsync_sin_GenerarDocumentosAsistencia_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().GenerarCertificadoAsistenciaAsync(null!));
	}

	[Fact]
	public async Task GenerarReporteAsistenciasAsync_sin_GenerarReportesDeCursada_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioReporte>().GenerarReporteAsistenciasAsync(null!));
	}

	[Fact]
	public async Task RegistrarMateriaAsync_sin_GestionarCurriculas_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioMateria>().RegistrarMateriaAsync(null!));
	}

	[Fact]
	public async Task CrearCatedraAsync_sin_GestionarCatedras_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCatedra>().CrearCatedraAsync(null!));
	}

	[Fact]
	public async Task InscribirCursanteAsync_sin_InscribirCursantes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCursante>().InscribirCursanteAsync(null!));
	}

	[Fact]
	public async Task ModificarCondicionDeRecursanteAsync_sin_InscribirCursantes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCursante>().ModificarCondicionDeRecursanteAsync(null!));
	}

	[Fact]
	public async Task RegistrarBajaDeCursanteAsync_sin_InscribirCursantes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCursante>().RegistrarBajaDeCursanteAsync(null!));
	}

	[Fact]
	public async Task CambiarDeDivisionAsync_sin_InscribirCursantes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCursante>().CambiarDeDivisionAsync(null!));
	}

	[Fact]
	public async Task RegistrarCalificacionAsync_sin_CargarCalificaciones_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCursante>().RegistrarCalificacionAsync(null!));
	}

	[Fact]
	public async Task AbrirPlanillaAsync_sin_TomarAsistencia_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioAsistencia>().AbrirPlanillaAsync(null!));
	}

	[Fact]
	public async Task EliminarPlanillaAsync_sin_TomarAsistencia_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioAsistencia>().EliminarPlanillaAsync(null!));
	}

	[Fact]
	public async Task RegistrarUsuarioAsync_sin_AdministrarUsuarios_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioUsuario>().RegistrarUsuarioAsync(null!));
	}

	[Fact]
	public async Task AsignarRolAsync_sin_AsignarRoles_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioUsuario>().AsignarRolAsync(null!));
	}

	[Fact]
	public async Task SolicitarLicencia_sin_GestionarDocentes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioLicencia>().SolicitarLicencia(null!));
	}

	[Fact]
	public async Task AprobarLicencia_sin_ningun_permiso_de_resolucion_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioLicencia>().AprobarLicencia(null!));
	}

	[Fact]
	public async Task RechazarLicencia_sin_ningun_permiso_de_resolucion_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioLicencia>().RechazarLicencia(null!));
	}

	/// <remarks>
	/// Antes aprobar y rechazar exigían <see cref="Permiso.GestionarDocentes"/>: quien cargaba la
	/// solicitud la decidía. Ahora son permisos aparte, y cargar no concede decidir.
	/// </remarks>
	[Fact]
	public async Task GestionarDocentes_no_alcanza_para_aprobar_ni_rechazar_licencias()
	{
		using var host = HostCon(Permiso.GestionarDocentes);
		var servicio = host.Resolver<IServicioLicencia>();

		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.AprobarLicencia(null!));
		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.RechazarLicencia(null!));
	}

	/// <remarks>
	/// Lo que se hace con una licencia aprobada lo decide quien la resolvió: ni la falta de todo
	/// permiso ni <see cref="Permiso.GestionarDocentes"/> alcanzan.
	/// </remarks>
	[Fact]
	public async Task Las_operaciones_sobre_una_licencia_aprobada_exigen_un_permiso_de_resolucion()
	{
		foreach (var host in new[] { HostSinPermisos(), HostCon(Permiso.GestionarDocentes) })
		{
			using var _ = host;
			var servicio = host.Resolver<IServicioLicencia>();

			await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.FinalizarLicencia(null!));
			await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.ExtenderLicencia(null!));
			await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.FijarFechaFinLicencia(null!));
			await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.DeclararLicenciaIndefinida(null!));
		}
	}

	[Fact]
	public async Task GenerarCertificadoAlumnoRegularAsync_sin_GenerarDocumentos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().GenerarCertificadoAlumnoRegularAsync(null!));
	}

	[Fact]
	public async Task GenerarReporteMatriculasAsync_sin_GenerarReportes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioReporte>().GenerarReporteMatriculasAsync(null!));
	}
	#endregion

	#region Los permisos partidos no se conceden entre sí
	/// <remarks>
	/// Varios permisos nacieron de partir uno existente, porque los diagramas de casos de uso
	/// reparten entre actores distintos lo que una sola atribución concedía junta. Estas pruebas
	/// son las que impiden que la partición se deshaga sin ruido: si alguien volviera a poner
	/// <c>GestionarCursos</c> en la guarda del preceptor, el resto de la suite seguiría en verde
	/// —el host sin permisos sigue siendo rechazado— y sólo fallaría acá.
	/// </remarks>
	[Fact]
	public async Task GestionarCursos_no_alcanza_para_designar_un_preceptor()
	{
		// CU-01/02/03 (divisiones) son de Secretaría Académica y CU-04/05/06 (preceptores) de
		// Secretaría: tener el primero no habilita el segundo.
		using var host = HostCon(Permiso.GestionarCursos);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDivision>().AsignarPreceptorAsync(null!));
	}

	[Fact]
	public async Task GestionarPreceptores_no_alcanza_para_dar_de_alta_una_division()
	{
		using var host = HostCon(Permiso.GestionarPreceptores);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDivision>().AgregarDivisionAsync(null!));
	}

	[Fact]
	public async Task GenerarDocumentos_no_alcanza_para_el_certificado_de_asistencia()
	{
		// CU-30 es el único documento de Preceptoría. Al revés también: ver la prueba siguiente.
		using var host = HostCon(Permiso.GenerarDocumentos);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().GenerarCertificadoAsistenciaAsync(null!));
	}

	[Fact]
	public async Task GenerarDocumentosAsistencia_no_alcanza_para_el_boletin()
	{
		using var host = HostCon(Permiso.GenerarDocumentosAsistencia);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().GenerarBoletinCalificacionesAsync(null!));
	}

	[Fact]
	public async Task GenerarReportes_no_alcanza_para_los_reportes_de_cursada()
	{
		using var host = HostCon(Permiso.GenerarReportes);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioReporte>().GenerarReporteCalificacionesAsync(null!));
	}

	[Fact]
	public async Task GenerarReportesDeCursada_no_alcanza_para_el_reporte_de_matriculas()
	{
		using var host = HostCon(Permiso.GenerarReportesDeCursada);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioReporte>().GenerarReporteMatriculasAsync(null!));
	}

	[Fact]
	public async Task GenerarConstanciaEscolaridad_no_alcanza_para_el_certificado_de_alumno_regular()
	{
		// CU-29 lo comparten Secretaría y Preceptoría, CU-28 es sólo de Secretaría: si CU-29
		// volviera a GenerarDocumentos, Preceptoría ganaría CU-28 sin que nada más fallara.
		using var host = HostCon(Permiso.GenerarConstanciaEscolaridad);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().GenerarCertificadoAlumnoRegularAsync(null!));
	}

	[Fact]
	public async Task GenerarDocumentos_no_alcanza_para_la_constancia_de_escolaridad()
	{
		using var host = HostCon(Permiso.GenerarDocumentos);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().GenerarConstanciaEscolaridadAsync(null!));
	}

	[Fact]
	public async Task GenerarDocumentos_no_alcanza_para_los_documentos_academicos()
	{
		// CU-31/32/33 son de Secretaría Académica, no de Secretaría.
		using var host = HostCon(Permiso.GenerarDocumentos);
		var servicio = host.Resolver<IServicioDocumento>();

		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarConstanciaMateriasAprobadasAsync(null!));
		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarConstanciaMateriasPendientesAsync(null!));
		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarBoletinCalificacionesAsync(null!));
	}

	[Fact]
	public async Task GenerarDocumentosAcademicos_no_alcanza_para_los_documentos_de_secretaria()
	{
		using var host = HostCon(Permiso.GenerarDocumentosAcademicos);
		var servicio = host.Resolver<IServicioDocumento>();

		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarCertificadoAlumnoRegularAsync(null!));
		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarConstanciaEscolaridadAsync(null!));
	}

	[Fact]
	public async Task GenerarReportes_no_alcanza_para_los_reportes_academicos()
	{
		// CU-37/38 son de Secretaría Académica; CU-34 de Secretaría.
		using var host = HostCon(Permiso.GenerarReportes);
		var servicio = host.Resolver<IServicioReporte>();

		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarReporteMateriasPendientesAsync(null!));
		await Should.ThrowAsync<PermisoDenegadoException>(() => servicio.GenerarReporteTrayectoriasAsync(null!));
	}

	[Fact]
	public async Task GenerarReportesAcademicos_no_alcanza_para_el_reporte_de_matriculas()
	{
		using var host = HostCon(Permiso.GenerarReportesAcademicos);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioReporte>().GenerarReporteMatriculasAsync(null!));
	}

	public static TheoryData<string> PERMISOS_DE_DOCUMENTOS => new()
	{
		nameof(Permiso.GenerarDocumentos),
		nameof(Permiso.GenerarConstanciaEscolaridad),
		nameof(Permiso.GenerarDocumentosAsistencia),
		nameof(Permiso.GenerarDocumentosAcademicos)
	};

	public static TheoryData<string> PERMISOS_DE_REPORTES => new()
	{
		nameof(Permiso.GenerarReportes),
		nameof(Permiso.GenerarReportesDeCursada),
		nameof(Permiso.GenerarReportesAcademicos)
	};

	/// <remarks>
	/// Los dos <c>ListarCiclosLectivosAsync</c> no son un caso de uso sino el combo de período de
	/// su pantalla, y por eso usan <c>ExigirAlguno</c>. Sin esto, un actor entraría a la pantalla
	/// —el menú lo deja con cualquier permiso de la familia— y no podría elegir período para lo
	/// que sí puede emitir.
	/// </remarks>
	[Theory]
	[MemberData(nameof(PERMISOS_DE_DOCUMENTOS))]
	public async Task El_combo_de_periodo_de_documentacion_lo_abre_cualquier_permiso_de_documentos(string nombre)
	{
		using var host = HostCon(PermisoPorNombre(nombre));

		(await host.Resolver<IServicioDocumento>().ListarCiclosLectivosAsync()).ShouldBeEmpty();
	}

	[Theory]
	[MemberData(nameof(PERMISOS_DE_REPORTES))]
	public async Task El_combo_de_periodo_de_reportes_lo_abre_cualquier_permiso_de_reportes(string nombre)
	{
		using var host = HostCon(PermisoPorNombre(nombre));

		(await host.Resolver<IServicioReporte>().ListarCiclosLectivosAsync()).ShouldBeEmpty();
	}

	private static Permiso PermisoPorNombre(string nombre) =>
		(Permiso) typeof(Permiso).GetField(nombre)!.GetValue(null)!;

	[Fact]
	public async Task El_combo_de_periodo_sigue_cerrado_sin_ninguno_de_los_dos()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocumento>().ListarCiclosLectivosAsync());
	}
	#endregion

	#region Bordes de la sesión
	[Fact]
	public async Task Una_sesion_cerrada_no_autoriza_ningun_caso_de_uso_de_escritura()
	{
		using var host = new HostDeServicios(sesion: SesionDePrueba.Cerrada());

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCurso>().RegistrarCurso(null!));
	}

	[Fact]
	public async Task Un_permiso_de_otro_modulo_no_alcanza_para_autorizar()
	{
		// Tiene GestionarAlumnos; pide un caso de uso que exige GestionarDocentes.
		using var host = HostCon(Permiso.GestionarAlumnos);

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().RegistrarDocenteAsync(null!));
	}

	[Fact]
	public async Task Con_el_permiso_correcto_la_guarda_deja_pasar_y_falla_mas_adelante()
	{
		using var host = HostCon(Permiso.GestionarDocentes);

		// Pasa la autorización y se rompe recién al mirar el request nulo: la guarda no es lo
		// que corta. Afirmar "no lanza PermisoDenegado" y no "no lanza nada" es deliberado.
		var excepcion = await Record.ExceptionAsync(
			() => host.Resolver<IServicioDocente>().RegistrarDocenteAsync(null!));

		excepcion.ShouldNotBeNull();
		excepcion.ShouldNotBeOfType<PermisoDenegadoException>();
	}

	[Fact]
	public async Task El_permiso_denegado_muestra_el_permiso_que_falta_y_deja_la_operacion_para_el_log()
	{
		using var host = HostSinPermisos();

		var excepcion = await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().RegistrarDocenteAsync(null!));

		// La operación la completa [CallerMemberName] en SesionActualExtensions.Exigir: es un nombre de
		// método, así que va al log y no al mensaje que muestra la UI.
		excepcion.Message.ShouldNotContain(nameof(IServicioDocente.RegistrarDocenteAsync));
		excepcion.DetalleTecnico().ShouldContain(nameof(IServicioDocente.RegistrarDocenteAsync));
		excepcion.Message.ShouldContain(Permiso.GestionarDocentes.Descripcion);
	}
	#endregion

	#region Decisiones de alcance
	[Fact]
	public async Task Los_casos_de_uso_de_lectura_quedan_abiertos_a_proposito()
	{
		// Decisión de alcance: la autorización cubre la
		// escritura; las consultas quedan sin guarda porque hay pantallas que leen datos de un
		// módulo ajeno para poblar combos (GestionDivisiones → ListarPreceptoresActivosAsync).
		using var host = HostSinPermisos();

		var cursos = await host.Resolver<IServicioCurso>().ListarCursosAsync();

		cursos.ShouldBeEmpty();
	}

	[Fact]
	public async Task El_login_no_exige_permiso_porque_es_quien_abre_la_sesion()
	{
		// Regresión del deadlock de autorización: ServicioAutenticacion.Login delega en
		// IServicioUsuario.BuscarUsuarioPorIDAsync. Si esa lectura exigiera AdministrarUsuarios,
		// para iniciar sesión haría falta ya tener una.
		using var host = HostSinPermisos();

		var excepcion = await Record.ExceptionAsync(
			() => host.Resolver<IServicioAutenticacion>().Login(null!));

		excepcion.ShouldNotBeOfType<PermisoDenegadoException>();
	}
	#endregion

	#region La guarda corre antes de abrir la transacción
	[Fact]
	public async Task RegistrarCurriculaAsync_sin_permiso_no_toca_la_transaccion()
	{
		// RegistrarCurriculaAsync es el ÚNICO caso de uso de Core que abre una transacción
		// explícita, y por eso es el único donde la guarda de permiso y el manejo de transacción
		// pueden pisarse. Tenía un solo catch alrededor de todo el método que llamaba siempre a
		// RollbackTransactionAsync: con la guarda fallando no había transacción iniciada, el
		// rollback reventaba con InvalidOperationException("No hay una transacción iniciada.")
		// desde UnitOfWork.TransaccionActual, y el PermisoDenegadoException llegaba al ViewModel
		// disfrazado de error de transacción.
		//
		// Esta prueba afirma la SECUENCIA, no el tipo de excepción, y la distinción es el punto:
		// UnitOfWorkFake tiene las transacciones como no-op y su rollback NO lanza, así que una
		// prueba que sólo esperara PermisoDenegadoException pasaba en verde con el bug puesto.
		// El fake es más indulgente que el UnitOfWork real; lo que delata el defecto es que el
		// rollback se haya llamado.
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCurricula>().RegistrarCurriculaAsync(null!));

		host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBeEmpty();
	}

	/// <remarks>
	/// El segundo caso de uso con transacción explícita, desde que el borrado de alumno cascadea a
	/// mano (registros de asistencia → cursantes → legajo). La prueba de arriba decía "es el ÚNICO de
	/// Core": ya no lo es, y esta existe para que el mismo defecto no reaparezca acá. Afirma la
	/// SECUENCIA y no el tipo de excepción, por el mismo motivo: <c>UnitOfWorkFake</c> tiene el
	/// rollback como no-op y no lanza, así que esperar sólo <c>PermisoDenegadoException</c> pasaría en
	/// verde con el bug puesto. Lo que delata el defecto es que se haya llamado al rollback.
	/// </remarks>
	[Fact]
	public async Task EliminarAlumnoAsync_sin_permiso_no_toca_la_transaccion()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioAlumno>().EliminarAlumnoAsync(null!));

		host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBeEmpty();
	}

	/// <remarks>
	/// El tercero, desde que el borrado de división cascadea a mano (cátedras → planillas →
	/// cursantes → división). Mismo motivo y misma forma que los dos de arriba: afirma la secuencia
	/// y no el tipo de excepción, porque el rollback del fake es un no-op que no lanza.
	/// </remarks>
	[Fact]
	public async Task EliminarDivisionAsync_sin_permiso_no_toca_la_transaccion()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDivision>().EliminarDivisionAsync(null!));

		host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBeEmpty();
	}

	/// <remarks>
	/// El cuarto. Acá el riesgo es mayor que en los otros tres, porque este caso de uso tiene
	/// <strong>dos guardas de negocio</strong> antes de la transacción —designaciones vigentes y
	/// último administrador— y la de permiso tiene que seguir siendo la primera de las tres.
	/// </remarks>
	[Fact]
	public async Task EliminarDocenteAsync_sin_permiso_no_toca_la_transaccion()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().EliminarDocenteAsync(null!));

		host.UnidadDeTrabajo.LlamadasDeTransaccion.ShouldBeEmpty();
	}

	[Fact]
	public async Task DesafectarDocenteAsync_sin_GestionarDocentes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().DesafectarDocenteAsync(null!));
	}

	[Fact]
	public async Task ActivarPuestoDocenteAsync_sin_GestionarDocentes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().ActivarPuestoDocenteAsync(null!));
	}
	#endregion

	#region Las lecturas de impacto de borrado, que SÍ exigen permiso
	/// <remarks>
	/// <para>
	/// Las tres consultas de impacto son la excepción declarada a
	/// <see cref="Los_casos_de_uso_de_lectura_quedan_abiertos_a_proposito"/>: existen sólo para
	/// servir a su borrado, lo que devuelven es el volumen de una trayectoria académica, y no las
	/// consume ninguna pantalla ajena ni ningún combo — así que no corren el riesgo que motivó dejar
	/// las ~30 lecturas de <c>Core</c> abiertas.
	/// </para>
	/// <para>
	/// Están afirmadas acá para que la asimetría sea deliberada y no un descuido heredado: si alguien
	/// "unificara" el criterio quitándoles la guarda, estas pruebas fallan.
	/// </para>
	/// </remarks>
	[Fact]
	public async Task ConsultarImpactoEliminacionDivisionAsync_sin_GestionarCursos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDivision>().ConsultarImpactoEliminacionDivisionAsync(null!));
	}

	[Fact]
	public async Task ConsultarImpactoEliminacionCursoAsync_sin_GestionarCursos_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioCurso>().ConsultarImpactoEliminacionCursoAsync(null!));
	}

	[Fact]
	public async Task ConsultarImpactoEliminacionDocenteAsync_sin_GestionarDocentes_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioDocente>().ConsultarImpactoEliminacionDocenteAsync(null!));
	}

	[Fact]
	public async Task ConsultarImpactoEliminacionMateriaAsync_sin_GestionarCurriculas_lanza_PermisoDenegado()
	{
		using var host = HostSinPermisos();

		await Should.ThrowAsync<PermisoDenegadoException>(
			() => host.Resolver<IServicioMateria>().ConsultarImpactoEliminacionMateriaAsync(null!));
	}
	#endregion
}
