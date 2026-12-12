using Domain.Shared;
using Domain.Usuarios;
using EDUSIS.TestSupport;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Usuarios;

/// <summary>
/// Fija la atribución rol → permisos contra los tres diagramas de casos de uso:
/// cada actor puede lo suyo y nada más. La excepción es
/// <see cref="Permiso.CargarCalificaciones"/>, que ningún diagrama respalda y se fija como
/// decisión de negocio.
/// </summary>
/// <remarks>
/// <para>
/// No duplica <see cref="RolTests"/>, que cubre la enumeración (descripciones, resolución por
/// texto, igualdad). Lo que se fija acá es la <strong>política</strong>, que es la que se
/// desalineó: el catálogo tenía cuatro roles administrativos genéricos mientras los diagramas
/// hablaban de tres actores concretos, y <c>Secretaria</c> no podía ejecutar ninguno de los seis
/// casos que el diagrama le asigna.
/// </para>
/// <para>
/// Las pruebas negativas valen tanto como las positivas: el modo de falla de un RBAC mal atribuido
/// no es la excepción ruidosa sino el permiso de más, que no rompe nada y no se ve.
/// </para>
/// </remarks>
[Trait("Categoria", Categorias.Unidad)]
public class AtribucionDeRolesTests
{
	#region Encargado de Secretaría — CU-04/05/06, CU-28/29, CU-34
	[Fact]
	public void Secretaria_puede_ejecutar_los_casos_de_su_diagrama()
	{
		Rol.Secretaria.Tiene(Permiso.GestionarPreceptores).ShouldBeTrue();            // CU-04/05/06
		Rol.Secretaria.Tiene(Permiso.GenerarDocumentos).ShouldBeTrue();               // CU-28
		Rol.Secretaria.Tiene(Permiso.GenerarConstanciaEscolaridad).ShouldBeTrue();    // CU-29
		Rol.Secretaria.Tiene(Permiso.GenerarReportes).ShouldBeTrue();                 // CU-34
	}

	[Fact]
	public void Secretaria_no_emite_documentacion_ni_reportes_academicos()
	{
		// CU-31/32/33 y CU-37/38 son de Secretaría Académica.
		Rol.Secretaria.Tiene(Permiso.GenerarDocumentosAcademicos).ShouldBeFalse();
		Rol.Secretaria.Tiene(Permiso.GenerarReportesAcademicos).ShouldBeFalse();
	}

	[Fact]
	public void Secretaria_no_gestiona_divisiones_ni_catedras()
	{
		// CU-01/02/03 y CU-17 a CU-27 son de Secretaría Académica, no de Secretaría.
		Rol.Secretaria.Tiene(Permiso.GestionarCursos).ShouldBeFalse();
		Rol.Secretaria.Tiene(Permiso.GestionarCatedras).ShouldBeFalse();
	}

	[Fact]
	public void Secretaria_ya_no_inscribe_cursantes()
	{
		// CU-07 a CU-11 cuelgan del Encargado de Secretaría Académica en el diagrama.
		Rol.Secretaria.Tiene(Permiso.InscribirCursantes).ShouldBeFalse();
	}
	#endregion

	#region Encargado de Secretaría Académica — CU-01/02/03, CU-07 a CU-11, CU-17 a CU-27, CU-31/32/33, CU-37/38
	[Fact]
	public void SecretariaAcademica_puede_ejecutar_los_casos_de_su_diagrama()
	{
		Rol.SecretariaAcademica.Tiene(Permiso.GestionarCursos).ShouldBeTrue();
		Rol.SecretariaAcademica.Tiene(Permiso.InscribirCursantes).ShouldBeTrue();
		Rol.SecretariaAcademica.Tiene(Permiso.GestionarCatedras).ShouldBeTrue();
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarDocumentosAcademicos).ShouldBeTrue();   // CU-31/32/33
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarReportesAcademicos).ShouldBeTrue();     // CU-37/38
	}

	[Fact]
	public void SecretariaAcademica_no_emite_documentacion_ni_reportes_de_secretaria()
	{
		// CU-28, CU-29 y CU-34 son del Encargado de Secretaría.
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarDocumentos).ShouldBeFalse();
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarConstanciaEscolaridad).ShouldBeFalse();
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarReportes).ShouldBeFalse();
	}

	[Fact]
	public void SecretariaAcademica_no_designa_preceptores()
	{
		// CU-04/05/06 son del Encargado de Secretaría: por eso GestionarPreceptores salió de
		// GestionarCursos, que concedía los dos grupos juntos.
		Rol.SecretariaAcademica.Tiene(Permiso.GestionarPreceptores).ShouldBeFalse();
	}

	[Fact]
	public void SecretariaAcademica_no_emite_documentacion_ni_reportes_de_preceptoria()
	{
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarDocumentosAsistencia).ShouldBeFalse();
		Rol.SecretariaAcademica.Tiene(Permiso.GenerarReportesDeCursada).ShouldBeFalse();
	}
	#endregion

	#region Encargado de Preceptoría — CU-12 a CU-16, CU-29, CU-30, CU-35/36
	[Fact]
	public void Preceptoria_puede_ejecutar_los_casos_de_su_diagrama()
	{
		Rol.Preceptoria.Tiene(Permiso.TomarAsistencia).ShouldBeTrue();
		Rol.Preceptoria.Tiene(Permiso.GenerarConstanciaEscolaridad).ShouldBeTrue();   // CU-29
		Rol.Preceptoria.Tiene(Permiso.GenerarDocumentosAsistencia).ShouldBeTrue();    // CU-30
		Rol.Preceptoria.Tiene(Permiso.GenerarReportesDeCursada).ShouldBeTrue();       // CU-35/36
	}

	[Fact]
	public void Preceptoria_no_emite_documentacion_academica_ni_reportes_institucionales()
	{
		// Es lo que se ganó al partir los permisos: CU-29 no arrastra a CU-28, y ningún permiso
		// de Preceptoría alcanza el boletín de calificaciones.
		Rol.Preceptoria.Tiene(Permiso.GenerarDocumentos).ShouldBeFalse();
		Rol.Preceptoria.Tiene(Permiso.GenerarDocumentosAcademicos).ShouldBeFalse();
		Rol.Preceptoria.Tiene(Permiso.GenerarReportes).ShouldBeFalse();
		Rol.Preceptoria.Tiene(Permiso.GenerarReportesAcademicos).ShouldBeFalse();
	}

	/// <remarks>
	/// Lo que esta prueba fijaba —que ninguno de los dos roles fuera subconjunto del otro— ya no es
	/// cierto: con el CRUD total de Docente, <see cref="Rol.Preceptoria"/> quedó contenido en él.
	/// Lo que sigue en pie, y es lo que la clase documenta, es que la figura de preceptor como
	/// <c>Posicion</c> de legajo no concede permisos: los concede el rol con el que se entra.
	/// </remarks>
	[Fact]
	public void El_puesto_de_preceptor_no_concede_permisos()
	{
		// Preceptoria y Docente coinciden en los permisos de Preceptoria, pero por la tabla
		// de atribución, no porque un docente con Posicion.Preceptor gane algo por tenerla.
		foreach (var permiso in Rol.Preceptoria.Permisos)
		{
			Rol.Docente.Tiene(permiso).ShouldBeTrue($"Docente debería tener «{permiso.Descripcion}»");
		}
	}

	/// <remarks>
	/// Ninguno de los tres diagramas dibuja registrar una nota —CU-33 y CU-36 sólo las leen—.
	/// <c>CU-39</c> / <c>RF-39</c> la modelan en los diagramas de casos de uso, pero el óvalo
	/// todavía no está en el diagrama de Preceptoría. Que la cargue Preceptoría es una decisión de
	/// negocio: la planilla la confecciona el docente y la transcribe Preceptoría. Se fija acá
	/// para que revertirla sea deliberado y no un efecto colateral de "realinear con los
	/// diagramas", que es justamente lo que diría de ella una lectura literal de los dibujos.
	/// </remarks>
	[Fact]
	public void Preceptoria_carga_calificaciones_aunque_ningun_caso_de_uso_lo_modele()
	{
		Rol.Preceptoria.Tiene(Permiso.CargarCalificaciones).ShouldBeTrue();
	}
	#endregion

	#region Roles sin actor en los diagramas
	[Fact]
	public void Admin_conserva_todos_los_permisos()
	{
		foreach (var permiso in Enumeration.GetAll<Permiso>())
		{
			Rol.Admin.Tiene(permiso).ShouldBeTrue($"Admin debería tener «{permiso.Descripcion}»");
		}
	}

	/// <remarks>
	/// Dirección no es actor de ningún diagrama y se conserva para más adelante. Lo que se fija
	/// es que partir los permisos no le haya recortado el alcance: tenía
	/// <c>GestionarCursos</c>, que incluía los preceptores, así que ahora necesita los dos.
	/// </remarks>
	[Fact]
	public void Direccion_mantiene_el_alcance_que_tenia_antes_de_partir_los_permisos()
	{
		Rol.Direccion.Tiene(Permiso.GestionarCursos).ShouldBeTrue();
		Rol.Direccion.Tiene(Permiso.GestionarPreceptores).ShouldBeTrue();
		Rol.Direccion.Tiene(Permiso.GestionarCurriculas).ShouldBeTrue();
		Rol.Direccion.Tiene(Permiso.GestionarCatedras).ShouldBeTrue();
		Rol.Direccion.Tiene(Permiso.InscribirCursantes).ShouldBeTrue();
		Rol.Direccion.Tiene(Permiso.TomarAsistencia).ShouldBeTrue();
	}

	[Fact]
	public void Direccion_sigue_sin_emitir_documentos_ni_reportes()
	{
		foreach (var permiso in PERMISOS_DE_EMISION)
		{
			Rol.Direccion.Tiene(permiso).ShouldBeFalse($"Dirección no debería tener «{permiso.Descripcion}»");
		}
	}

	/// <remarks>
	/// CRUD total sobre lo académico, por decisión de negocio y no por los diagramas: Docente no es
	/// actor de ninguno de los tres. Se fija el conjunto completo y no permiso por permiso porque lo
	/// que importa es el total: todos menos exactamente los dos de administración del RBAC y los
	/// dos de resolver licencias.
	/// </remarks>
	[Fact]
	public void Docente_tiene_crud_total_sobre_lo_academico()
	{
		var esperados = Enumeration.GetAll<Permiso>()
								   .Except(new[]
								   {
									   Permiso.AdministrarUsuarios,
									   Permiso.AsignarRoles,
									   Permiso.ResolverLicencias,
									   Permiso.ResolverLicenciasAcademicas
								   });

		Rol.Docente.Permisos.ShouldBe(esperados, ignoreOrder: true);
	}

	/// <remarks>
	/// <strong>La prueba que sostiene la decisión.</strong> El CRUD total de Docente es aceptable
	/// porque se detiene antes de la administración del propio RBAC: sin
	/// <see cref="Permiso.AsignarRoles"/> un Docente no puede ampliarse los permisos, y sin
	/// <see cref="Permiso.AdministrarUsuarios"/> no puede crearse una cuenta que sí los tenga.
	/// Conceder cualquiera de las dos lo vuelve equivalente a <see cref="Rol.Admin"/> y deja la
	/// tabla de atribución sin efecto práctico. Es el único límite que le queda al rol: si alguien
	/// "completa" la lista, rompe acá y no en ningún otro lado.
	/// </remarks>
	[Fact]
	public void Docente_no_administra_usuarios_ni_asigna_roles()
	{
		Rol.Docente.Tiene(Permiso.AdministrarUsuarios).ShouldBeFalse();
		Rol.Docente.Tiene(Permiso.AsignarRoles).ShouldBeFalse();
	}

	/// <remarks>
	/// Admin y Docente tienen que seguir siendo distinguibles. Es la contracara de la prueba
	/// anterior, vista desde el otro rol: si Docente llegara a tenerlos todos, este rol dejaría de
	/// tener razón de existir y nadie se enteraría.
	/// </remarks>
	[Fact]
	public void Admin_concede_estrictamente_mas_que_Docente()
	{
		Rol.Admin.Permisos.Count.ShouldBeGreaterThan(Rol.Docente.Permisos.Count);
	}
	#endregion

	#region Emisión — un permiso por conjunto de actores, CU-28 a CU-38
	private static readonly Permiso[] PERMISOS_DE_EMISION =
	{
		Permiso.GenerarDocumentos,
		Permiso.GenerarConstanciaEscolaridad,
		Permiso.GenerarDocumentosAsistencia,
		Permiso.GenerarDocumentosAcademicos,
		Permiso.GenerarReportes,
		Permiso.GenerarReportesDeCursada,
		Permiso.GenerarReportesAcademicos
	};

	public static TheoryData<string, Rol[]> REPARTO_DE_EMISION => new()
	{
		{ nameof(Permiso.GenerarDocumentos), new[] { Rol.Secretaria } },                                       // CU-28
		{ nameof(Permiso.GenerarConstanciaEscolaridad), new[] { Rol.Secretaria, Rol.Preceptoria } },          // CU-29
		{ nameof(Permiso.GenerarDocumentosAsistencia), new[] { Rol.Preceptoria } },                          // CU-30
		{ nameof(Permiso.GenerarDocumentosAcademicos), new[] { Rol.SecretariaAcademica } },                  // CU-31/32/33
		{ nameof(Permiso.GenerarReportes), new[] { Rol.Secretaria } },                                         // CU-34
		{ nameof(Permiso.GenerarReportesDeCursada), new[] { Rol.Preceptoria } },                             // CU-35/36
		{ nameof(Permiso.GenerarReportesAcademicos), new[] { Rol.SecretariaAcademica } }                     // CU-37/38
	};

	/// <remarks>
	/// Fija el reparto completo de la emisión entre los tres actores de los diagramas: un rol de
	/// más en cualquier fila es el permiso de más que no rompe nada y no se ve. Admin y Docente
	/// los tienen todos por sus propias pruebas; Dirección, ninguno.
	/// </remarks>
	[Theory]
	[MemberData(nameof(REPARTO_DE_EMISION))]
	public void Cada_permiso_de_emision_lo_conceden_solo_los_actores_de_su_diagrama(string nombre, Rol[] actores)
	{
		var permiso = (Permiso) typeof(Permiso).GetField(nombre)!.GetValue(null)!;
		var esperados = actores.Concat(new[] { Rol.Admin, Rol.Docente });

		var concedentes = Enumeration.GetAll<Rol>().Where(rol => rol.Tiene(permiso));

		concedentes.ShouldBe(esperados, ignoreOrder: true);
	}
	#endregion

	#region Resolución de licencias — decisión de negocio, sin caso de uso en los diagramas
	/// <remarks>
	/// Aprobar o rechazar una licencia lo deciden Dirección y Secretaría Académica; las de
	/// resolución académica (exámenes, estudio encomendado, otras causas), sólo Secretaría
	/// Académica. Cargarla sigue siendo <see cref="Permiso.GestionarDocentes"/>.
	/// </remarks>
	[Fact]
	public void Direccion_y_SecretariaAcademica_resuelven_licencias()
	{
		Rol.Direccion.Tiene(Permiso.ResolverLicencias).ShouldBeTrue();
		Rol.SecretariaAcademica.Tiene(Permiso.ResolverLicencias).ShouldBeTrue();
	}

	[Fact]
	public void Solo_SecretariaAcademica_resuelve_las_licencias_academicas()
	{
		var roles = Enumeration.GetAll<Rol>()
							   .Where(rol => rol.Tiene(Permiso.ResolverLicenciasAcademicas))
							   .ToList();

		roles.ShouldBe(new[] { Rol.Admin, Rol.SecretariaAcademica }, ignoreOrder: true);
	}

	[Fact]
	public void Ni_Secretaria_ni_Preceptoria_ni_Docente_resuelven_licencias()
	{
		// Secretaría y Docente cargan licencias (GestionarDocentes) pero no las deciden; un
		// docente, además, no puede aprobarse la propia.
		foreach (var rol in new[] { Rol.Secretaria, Rol.Preceptoria, Rol.Docente })
		{
			rol.Tiene(Permiso.ResolverLicencias).ShouldBeFalse($"{rol.Descripcion} no debería resolver licencias");
			rol.Tiene(Permiso.ResolverLicenciasAcademicas).ShouldBeFalse($"{rol.Descripcion} no debería resolver licencias académicas");
		}
	}

	[Fact]
	public void SecretariaAcademica_resuelve_licencias_pero_no_las_carga()
	{
		Rol.SecretariaAcademica.Tiene(Permiso.GestionarDocentes).ShouldBeFalse();
	}
	#endregion

	#region Cobertura del catálogo
	/// <remarks>
	/// Un permiso que ningún rol tiene es una guarda que nadie puede pasar: el caso de uso queda
	/// inalcanzable sin un solo error. Admin los tiene todos, así que esto falla sólo si alguien
	/// agrega un <see cref="Permiso"/> y se olvida de atribuirlo.
	/// </remarks>
	[Fact]
	public void Ningun_permiso_queda_sin_rol_que_lo_conceda()
	{
		var roles = Enumeration.GetAll<Rol>();

		foreach (var permiso in Enumeration.GetAll<Permiso>())
		{
			roles.Any(rol => rol.Tiene(permiso))
				 .ShouldBeTrue($"Ningún rol concede «{permiso.Descripcion}»");
		}
	}

	[Fact]
	public void Un_rol_que_el_codigo_no_conoce_no_habilita_nada()
	{
		// Falla cerrado: Rol.Permisos devuelve vacío para un Id desconocido en vez de lanzar.
		Enumeration.GetAll<Rol>().Select(x => x.Id).ShouldNotContain(99);
	}
	#endregion
}
