using Core.ServicioAlumnos;
using Core.ServicioAlumnos.DTOs.Requests;
using Core.ServicioCursantes;
using Core.ServicioCursantes.DTOs.Requests;
using Core.ServicioCursos;
using Core.ServicioCursos.DTOs.Responses;
using Core.ServicioDivisiones;
using Core.ServicioDivisiones.DTOs.Requests;
using Core.ServicioDivisiones.DTOs.Responses;
using Domain.Cursos;
using Domain.Shared;
using NSubstitute;
using Shouldly;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using System.IO;
using WPF_Desktop.ViewModels.Alumnos;
using WPF_Desktop.ViewModels.Cursos;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Cubre <see cref="InscripcionAlumnoViewModel"/> y la parte testeable de
/// <see cref="RegistrarAlumnoViewModel"/>: la inscripcion llega a <see cref="IServicioCursante.InscribirCursanteAsync"/>,
/// el periodo sale de <see cref="CicloLectivoStore"/>, el alumno de <see cref="LegajoStore"/> y la UI no reimplementa la
/// validacion de cupo (la hace <c>Core</c>: la UI solo muestra la excepcion).
/// <para>
/// <c>RegistrarAlumnoViewModel</c> ya no usa <c>MessageBox.Show</c>: avisa por <c>IDialogService</c>, que acá se dobla
/// con <see cref="Dobles.DialogServiceFalso"/>. El comentario anterior decia que su guardado solo se podia cubrir por
/// guarda sobre el codigo fuente justamente porque el MessageBox bloqueaba el hilo de la prueba.
/// </para>
/// <para>
/// Por eso la region del alta de alumno cubre el alta por <strong>ejecucion</strong> y no solo por guarda sobre el codigo
/// fuente. La guarda estatica se conserva para que la migracion no se revierta por descuido.
/// </para>
/// </summary>
public class AlumnosInscripcionViewModelTests
{
	private const string CicloDelStore = "2031";

	private sealed class Contexto
	{
		public IServicioCurso ServicioCursos { get; } = Substitute.For<IServicioCurso>();
		public IServicioCursante ServicioCursantes { get; } = Substitute.For<IServicioCursante>();
		public IServicioDivision ServicioDivisiones { get; } = Substitute.For<IServicioDivision>();
		public LegajoStore LegajoStore { get; } = new();
		public CicloLectivoStore CicloLectivoStore { get; } = new();

		/// <summary>
		/// Doble del servicio de diálogos: las dos pantallas pasaron a avisar por acá en lugar de
		/// abrir un <c>MessageBox</c>, así que la prueba puede leer lo que le dijeron al usuario.
		/// </summary>
		public DialogServiceFalso Dialogos { get; } = new();

		public NavegacionFalsa<GestionAlumnosViewModel> NavegarAAlumnos { get; } = new();
		public NavegacionFalsa<PerfilAlumnoViewModel> NavegarAlPerfil { get; } = new();

		public Guid AlumnoID { get; } = Guid.NewGuid();
		public CursoResponse Primero { get; } = new(Guid.NewGuid(), nameof(Grado.Primero), nameof(NivelEducativo.Secundaria));
		public CursoResponse Segundo { get; } = new(Guid.NewGuid(), nameof(Grado.Segundo), nameof(NivelEducativo.Secundaria));
		public DivisionResponse DivisionA { get; } = new(Guid.NewGuid(), "A", null, null, 0);
		public DivisionResponse DivisionB { get; } = new(Guid.NewGuid(), "B", null, null, 0);

		public Contexto()
		{
			CicloLectivoStore.CicloLectivo = CicloDelStore;
			LegajoStore.PersonaID = AlumnoID;

			ServicioCursos.ListarCursosAsync()
						  .Returns(Task.FromResult<IReadOnlyCollection<CursoResponse>>(new List<CursoResponse> { Primero, Segundo }));
			ServicioDivisiones.ListarDivisionesAsync(Arg.Any<ListarDivisionesRequest>())
							  .Returns(Task.FromResult<IReadOnlyCollection<DivisionResponse>>(new List<DivisionResponse> { DivisionA, DivisionB }));
		}

		public InscripcionAlumnoViewModel CrearInscripcion()
		{
			return new InscripcionAlumnoViewModel(ServicioCursos, ServicioCursantes, ServicioDivisiones, Dialogos, NavegarAAlumnos, LegajoStore, CicloLectivoStore, new SesionFalsa(), ServicioAlumnos);
		}

		/// <summary>
		/// El doble del servicio de alumnos es del contexto y no una instancia anónima dentro de
		/// <c>CrearRegistro</c>: las pruebas del alta de alumno necesitan configurarlo antes de
		/// construir el ViewModel y leer qué recibió después.
		/// </summary>
		public IServicioAlumno ServicioAlumnos { get; } = Substitute.For<IServicioAlumno>();

		public RegistrarAlumnoViewModel CrearRegistro()
		{
			return new RegistrarAlumnoViewModel(ServicioAlumnos, ServicioCursos, ServicioDivisiones, Dialogos, NavegarAAlumnos, CicloLectivoStore, new SesionFalsa(), NavegarAlPerfil, LegajoStore);
		}
	}

	#region InscripcionAlumnoViewModel
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_periodo_sale_del_CicloLectivoStore()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearInscripcion();

		viewModel.Periodo.ShouldBe(CicloDelStore);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_periodo_acompania_al_store_sin_estado_propio()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();

		contexto.CicloLectivoStore.CicloLectivo = "2040";

		viewModel.Periodo.ShouldBe("2040");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Los_cursos_se_cargan_desde_IServicioCurso()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearInscripcion();

		viewModel.Cursos.Select(c => c.CursoID).ShouldBe(new[] { contexto.Primero.CursoID, contexto.Segundo.CursoID });
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Elegir_un_curso_pide_las_divisiones_de_ese_curso_en_el_ciclo_del_store()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();

		viewModel.Curso = viewModel.Cursos[1];

		contexto.ServicioDivisiones.Received(1).ListarDivisionesAsync(Arg.Is<ListarDivisionesRequest>(r =>
			r.CursoID == contexto.Segundo.CursoID &&
			r.CicloLectivo == CicloDelStore));
		viewModel.Divisiones.Select(d => d.DivisionID).ShouldBe(new[] { contexto.DivisionA.DivisionID, contexto.DivisionB.DivisionID });
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Cambiar_de_curso_descarta_la_division_elegida()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];

		viewModel.Curso = viewModel.Cursos[1];

		viewModel.Division.ShouldBeNull();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Inscribir_solo_se_habilita_con_curso_y_division()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.InscribirCommand.CanExecute(null).ShouldBeFalse();

		viewModel.Curso = viewModel.Cursos[0];
		viewModel.InscribirCommand.CanExecute(null).ShouldBeFalse();

		viewModel.Division = viewModel.Divisiones[0];
		viewModel.InscribirCommand.CanExecute(null).ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Inscribir_llega_a_InscribirCursanteAsync_con_curso_division_alumno_del_store_periodo_y_recursante()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[1];
		viewModel.EsRecursante = true;

		await viewModel.InscribirCommand.ExecuteAsync(null);

		await contexto.ServicioCursantes.Received(1).InscribirCursanteAsync(
			new RegistrarCursanteRequest(contexto.Primero.CursoID, contexto.DivisionB.DivisionID, contexto.AlumnoID, CicloDelStore, DateTime.Today, true));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void La_fecha_de_inicio_viene_precargada_con_la_de_hoy()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearInscripcion();

		viewModel.FechaInicio.ShouldBe(DateTime.Today);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Inscribir_manda_la_fecha_de_inicio_que_ingreso_el_usuario_y_no_la_de_hoy()
	{
		// CUR-1: la fecha de inicio la decide el usuario. Antes la forzaba Core con DateTime.Today.
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];
		var fecha = DateTime.Today.AddDays(-30);
		viewModel.FechaInicio = fecha;

		await viewModel.InscribirCommand.ExecuteAsync(null);

		await contexto.ServicioCursantes.Received(1).InscribirCursanteAsync(
			Arg.Is<RegistrarCursanteRequest>(r => r.FechaInicio == fecha));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Inscribir_sin_marcar_recursante_envia_EsRecursante_en_false()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];

		await viewModel.InscribirCommand.ExecuteAsync(null);

		await contexto.ServicioCursantes.Received(1).InscribirCursanteAsync(Arg.Is<RegistrarCursanteRequest>(r => r.EsRecursante == false));
	}

	/// <summary>
	/// La inscripción de un alumno existente muestra la misma franja de encuadre que el alta, con
	/// la edad que <c>Core</c> calcula de la fecha de nacimiento guardada.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Al_elegir_curso_muestra_el_encuadre_etario_del_alumno()
	{
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ConsultarEncuadreEtarioAsync(Arg.Any<ConsultarEncuadreEtarioRequest>())
				.Returns(Task.FromResult(new EncuadreEtarioResponse(Edad: 15, EdadEsperada: 12, AniosDeDesvio: 3, ConSobreedad: true, PorDebajoDeLaEdadEsperada: false)));
		var viewModel = contexto.CrearInscripcion();

		viewModel.Curso = viewModel.Cursos[0];

		contexto.ServicioAlumnos.Received(1).ConsultarEncuadreEtarioAsync(Arg.Is<ConsultarEncuadreEtarioRequest>(r =>
			r.AlumnoID == contexto.AlumnoID && r.Grado == contexto.Primero.Grado));
		viewModel.EncuadreMedicion.ShouldStartWith("15 años");
		viewModel.EncuadreDesvio.ShouldBe("+3");
		viewModel.EncuadreGuia.ShouldContain("repitencia");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Si_la_consulta_del_encuadre_falla_la_franja_queda_vacia_sin_dialogo()
	{
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ConsultarEncuadreEtarioAsync(Arg.Any<ConsultarEncuadreEtarioRequest>())
				.Returns(Task.FromException<EncuadreEtarioResponse>(new InvalidOperationException("falla")));
		var viewModel = contexto.CrearInscripcion();

		viewModel.Curso = viewModel.Cursos[0];

		viewModel.EncuadreMedicion.ShouldBeEmpty();
		contexto.Dialogos.Errores.ShouldBeEmpty();
		viewModel.Divisiones.ShouldNotBeEmpty();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Una_inscripcion_exitosa_avisa_y_limpia_la_seleccion()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];
		viewModel.EsRecursante = true;

		await viewModel.InscribirCommand.ExecuteAsync(null);

		// El éxito dejó de escribirse en el aviso ámbar de la pantalla —donde se veía igual que
		// un error— y sale como aviso al pie, que se va solo.
		contexto.Dialogos.Informaciones.ShouldHaveSingleItem().Titulo.ShouldBe("Alumno inscripto");
		viewModel.HabilitarMessage.ShouldBeFalse();
		viewModel.Message.ShouldBeEmpty();
		viewModel.Curso.ShouldBeNull();
		viewModel.Division.ShouldBeNull();
		viewModel.EsRecursante.ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_Core_rechaza_por_cupo_la_UI_solo_muestra_la_excepcion_y_no_la_propaga()
	{
		var contexto = new Contexto();
		contexto.ServicioCursantes.InscribirCursanteAsync(Arg.Any<RegistrarCursanteRequest>())
				.Returns(Task.FromException(new InvalidOperationException("La division no tiene cupo disponible.")));
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];

		await Should.NotThrowAsync(async () =>
		{
			await viewModel.InscribirCommand.ExecuteAsync(null);
		});

		// El rechazo de Core va al diálogo, que exige acuse: un aviso al pie que se desvanece a
		// los cinco segundos es lo último que conviene para la única pista de por qué no se
		// pudo inscribir.
		contexto.Dialogos.Errores.ShouldHaveSingleItem().Mensaje.ShouldBe("La division no tiene cupo disponible.");
		contexto.Dialogos.Informaciones.ShouldBeEmpty();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task La_UI_no_reimplementa_el_cupo_y_solo_consulta_divisiones_para_el_combo()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];

		await viewModel.InscribirCommand.ExecuteAsync(null);

		var metodosLlamados = contexto.ServicioDivisiones.ReceivedCalls().Select(c => c.GetMethodInfo().Name).Distinct().ToList();
		metodosLlamados.ShouldBe(new[] { nameof(IServicioDivision.ListarDivisionesAsync) });
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Inscribir_sin_curso_o_sin_division_no_llega_al_servicio()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearInscripcion();
		viewModel.Curso = viewModel.Cursos[0];

		await viewModel.InscribirCommand.ExecuteAsync(null);

		await contexto.ServicioCursantes.DidNotReceive().InscribirCursanteAsync(Arg.Any<RegistrarCursanteRequest>());
	}
	#endregion

	#region RegistrarAlumnoViewModel
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void RegistrarAlumno_toma_el_periodo_inicial_del_CicloLectivoStore()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearRegistro();

		viewModel.Periodo.ShouldBe(CicloDelStore);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void RegistrarAlumno_carga_los_cursos_desde_IServicioCurso()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearRegistro();

		viewModel.Cursos.Select(c => c.CursoID).ShouldBe(new[] { contexto.Primero.CursoID, contexto.Segundo.CursoID });
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void RegistrarAlumno_al_elegir_curso_pide_las_divisiones_del_ciclo_del_store()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearRegistro();

		viewModel.Curso = viewModel.Cursos[0];

		contexto.ServicioDivisiones.Received(1).ListarDivisionesAsync(Arg.Is<ListarDivisionesRequest>(r =>
			r.CursoID == contexto.Primero.CursoID &&
			r.CicloLectivo == CicloDelStore));
		viewModel.Divisiones.Count.ShouldBe(2);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void RegistrarAlumno_Guardar_exige_curso_y_division()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearRegistro();
		viewModel.GuardarCommand.CanExecute(null).ShouldBeFalse();

		viewModel.Curso = viewModel.Cursos[0];
		viewModel.GuardarCommand.CanExecute(null).ShouldBeFalse();

		viewModel.Division = viewModel.Divisiones[0];
		viewModel.GuardarCommand.CanExecute(null).ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void RegistrarAlumno_alta_e_inscripcion_llegan_juntas_a_Core_y_no_reimplementa_el_cupo()
	{
		var fuente = RaizDelRepositorio.Leer("WPF_Desktop/ViewModels/Alumnos/RegistrarAlumnoViewModel.cs");

		fuente.ShouldContain("await _servicioAlumnos.RegistrarEInscribirAlumnoAsync(");
		fuente.ShouldNotContain("RegistrarAlumnoAsync(");
		fuente.ShouldNotContain("InscribirCursanteAsync(");
		fuente.ShouldNotContain("ContarCursantes");
		fuente.ShouldNotContain("ValidarCupo");
		fuente.ShouldNotContain("//TODO: Refactorizar");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void InscripcionAlumno_la_inscripcion_llega_a_IServicioCursante_y_no_reimplementa_el_cupo()
	{
		var fuente = RaizDelRepositorio.Leer("WPF_Desktop/ViewModels/Alumnos/InscripcionAlumnoViewModel.cs");

		fuente.ShouldContain("await _servicioCursantes.InscribirCursanteAsync(");
		fuente.ShouldContain("_legajoStore.PersonaID");
		fuente.ShouldNotContain("ContarCursantes");
		fuente.ShouldNotContain("ValidarCupo");
	}
	#endregion

	#region El alta de alumno por ejecución
	/// <summary>
	/// Deja los tres sub-ViewModels con datos válidos, que es la precondición de
	/// <c>ContinuarCommand</c>: sin esto corta en la guarda de campos vacíos.
	/// </summary>
	private static void CompletarFormulario(RegistrarAlumnoViewModel viewModel)
	{
		viewModel.InformacionPersonal.Apellido = "Perez";
		viewModel.InformacionPersonal.Nombre = "Ana";
		viewModel.InformacionPersonal.DocumentoNacionalIdentidad = "33998731";
		viewModel.InformacionPersonal.Sexo = "Femenino";
		viewModel.InformacionPersonal.Nacionalidad = "Argentina";
		viewModel.InformacionPersonal.FechaNacimiento = DateTime.Today.AddYears(-12);
		viewModel.Domicilio.Calle = "Rivadavia";
		viewModel.Domicilio.Altura = "1234";
		viewModel.Domicilio.Vivienda = "Casa";
		viewModel.Domicilio.Localidad = "Moron";
		viewModel.Domicilio.Provincia = "Buenos Aires";
		viewModel.Domicilio.Pais = "Argentina";
		viewModel.Contacto.Telefono = "1144556677";
		viewModel.Contacto.Email = "ana.perez@ejemplo.com";
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Continuar_con_un_campo_vacio_avisa_y_NO_borra_lo_que_el_usuario_cargo()
	{
		// El defecto que cubre esta prueba: la rama de campos incompletos reemplazaba los tres
		// sub-ViewModels por instancias vacías, así que olvidarse el teléfono borraba también el
		// nombre, el DNI y el domicilio ya tipeados. Avisar no puede costar el formulario entero.
		var contexto = new Contexto();
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);
		viewModel.Contacto.Telefono = string.Empty;

		await viewModel.ContinuarCommand.ExecuteAsync(null);

		viewModel.InformacionPersonal.Apellido.ShouldBe("Perez");
		viewModel.InformacionPersonal.Nombre.ShouldBe("Ana");
		viewModel.InformacionPersonal.DocumentoNacionalIdentidad.ShouldBe("33998731");
		viewModel.Domicilio.Calle.ShouldBe("Rivadavia");
		viewModel.Contacto.Email.ShouldBe("ana.perez@ejemplo.com");

		// Falta un dato, no se rompió nada: es una advertencia y nombra el campo que falta.
		contexto.Dialogos.Advertencias.ShouldHaveSingleItem();
		contexto.Dialogos.Advertencias[0].Mensaje.ShouldContain("teléfono");
		viewModel.Tab.ShouldBe(0);
	}

	/// <remarks>
	/// Antes este paso ya daba de alta al alumno; si después la inscripción fallaba, quedaba
	/// registrado sin curso. Ahora no guarda nada: el alta va junto con la inscripción.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Continuar_pasa_a_la_solapa_de_inscripcion_sin_dar_de_alta_al_alumno()
	{
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>()).Returns(Task.FromResult(false));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);

		await viewModel.ContinuarCommand.ExecuteAsync(null);

		viewModel.Tab.ShouldBe(1);
		await contexto.ServicioAlumnos.DidNotReceive().RegistrarAlumnoAsync(Arg.Any<RegistrarAlumnoRequest>());
		await contexto.ServicioAlumnos.DidNotReceive().RegistrarEInscribirAlumnoAsync(Arg.Any<RegistrarEInscribirAlumnoRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Continuar_no_pregunta_nada()
	{
		// El botón dice "Continuar" y lo que hace es continuar; preguntarlo de nuevo no agregaba
		// información. Si alguien vuelve a meter un diálogo acá, esta prueba lo marca.
		var contexto = new Contexto();
		contexto.Dialogos.RespuestaDeConfirmacion = false;
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>()).Returns(Task.FromResult(false));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);

		await viewModel.ContinuarCommand.ExecuteAsync(null);

		contexto.Dialogos.Confirmaciones.ShouldBeEmpty();
		contexto.Dialogos.Solicitudes.ShouldBeEmpty();
		viewModel.Tab.ShouldBe(1);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Guardar_da_de_alta_e_inscribe_en_una_sola_llamada_con_los_datos_de_los_dos_pasos()
	{
		var contexto = new Contexto();
		var alumnoID = Guid.NewGuid();
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>()).Returns(Task.FromResult(false));
		contexto.ServicioAlumnos.RegistrarEInscribirAlumnoAsync(Arg.Any<RegistrarEInscribirAlumnoRequest>()).Returns(Task.FromResult(alumnoID));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);
		await viewModel.ContinuarCommand.ExecuteAsync(null);
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];

		await viewModel.GuardarCommand.ExecuteAsync(null);

		await contexto.ServicioAlumnos.Received(1).RegistrarEInscribirAlumnoAsync(Arg.Is<RegistrarEInscribirAlumnoRequest>(r =>
			r.Alumno.Apellido == "Perez" && r.Alumno.DNI == "33998731" && r.Alumno.Email == "ana.perez@ejemplo.com" &&
			r.CursoID == contexto.Primero.CursoID &&
			r.DivisionID == contexto.DivisionA.DivisionID &&
			r.Periodo == CicloDelStore));
		await contexto.ServicioAlumnos.DidNotReceive().RegistrarAlumnoAsync(Arg.Any<RegistrarAlumnoRequest>());
		await contexto.ServicioCursantes.DidNotReceive().InscribirCursanteAsync(Arg.Any<RegistrarCursanteRequest>());

		// Tras inscribir se abre la ficha del alumno nuevo, en lugar de dejar el formulario vacío.
		contexto.LegajoStore.PersonaID.ShouldBe(alumnoID);
		contexto.NavegarAlPerfil.Llamadas.ShouldBe(1);
		contexto.Dialogos.Informaciones.ShouldHaveSingleItem().Titulo.ShouldBe("Alumno inscripto");
	}

	/// <summary>
	/// Un formato inválido del paso 1 se marca al continuar, junto al campo, y no recién al inscribir.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Un_formato_invalido_del_paso_1_se_marca_al_continuar()
	{
		var contexto = new Contexto();
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);
		viewModel.InformacionPersonal.DocumentoNacionalIdentidad = "123";

		await viewModel.ContinuarCommand.ExecuteAsync(null);

		viewModel.Tab.ShouldBe(0);
		viewModel.InformacionPersonal.HasErrors.ShouldBeTrue();
		viewModel.ErroresDelPaso.ShouldStartWith("Hay 1 dato");
		await contexto.ServicioAlumnos.DidNotReceive().ExisteDocumentoAsync(Arg.Any<DocumentoRequest>());
	}

	/// <remarks>Regresión: la fecha arrancaba en 01/01/0001, que pasaba como cargada.</remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void La_fecha_de_nacimiento_arranca_vacia()
	{
		var viewModel = new Contexto().CrearRegistro();

		viewModel.InformacionPersonal.FechaNacimiento.ShouldBeNull();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Guardar_con_un_dato_personal_borrado_vuelve_al_paso_1_y_no_llama_a_Core()
	{
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>()).Returns(Task.FromResult(false));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);
		await viewModel.ContinuarCommand.ExecuteAsync(null);
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];
		viewModel.InformacionPersonal.Apellido = string.Empty;

		await viewModel.GuardarCommand.ExecuteAsync(null);

		viewModel.Tab.ShouldBe(0);
		contexto.Dialogos.Advertencias.ShouldHaveSingleItem().Mensaje.ShouldContain("apellido");
		await contexto.ServicioAlumnos.DidNotReceive().RegistrarEInscribirAlumnoAsync(Arg.Any<RegistrarEInscribirAlumnoRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_Core_rechaza_el_alta_con_inscripcion_la_UI_muestra_el_error_y_conserva_los_datos()
	{
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>()).Returns(Task.FromResult(false));
		contexto.ServicioAlumnos.RegistrarEInscribirAlumnoAsync(Arg.Any<RegistrarEInscribirAlumnoRequest>())
				.Returns(Task.FromException<Guid>(new InvalidOperationException("Sin cupo")));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);
		await viewModel.ContinuarCommand.ExecuteAsync(null);
		viewModel.Curso = viewModel.Cursos[0];
		viewModel.Division = viewModel.Divisiones[0];

		await Should.NotThrowAsync(async () => await viewModel.GuardarCommand.ExecuteAsync(null));

		contexto.Dialogos.Errores.ShouldHaveSingleItem().Mensaje.ShouldBe("Sin cupo");
		viewModel.InformacionPersonal.Apellido.ShouldBe("Perez");
		viewModel.Tab.ShouldBe(1);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Un_documento_duplicado_avisa_sin_borrar_lo_tipeado_y_no_registra()
	{
		// Master borraba el documento al avisar. Acá queda: el caso corriente es un dígito mal
		// tipeado, y vaciar el campo obliga a escribir los ocho de nuevo para corregir uno.
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>()).Returns(Task.FromResult(true));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);

		await viewModel.ContinuarCommand.ExecuteAsync(null);

		viewModel.InformacionPersonal.DocumentoNacionalIdentidad.ShouldBe("33998731");
		viewModel.InformacionPersonal.Apellido.ShouldBe("Perez");
		contexto.Dialogos.Advertencias.ShouldHaveSingleItem();
		viewModel.Tab.ShouldBe(0);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_falla_la_consulta_del_documento_la_UI_muestra_el_error_y_no_lo_propaga()
	{
		// Con async void esta excepción se perdía en el SynchronizationContext en vez de llegar acá.
		var contexto = new Contexto();
		contexto.ServicioAlumnos.ExisteDocumentoAsync(Arg.Any<DocumentoRequest>())
				.Returns(Task.FromException<bool>(new InvalidOperationException("Sin conexión")));
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);

		await Should.NotThrowAsync(async () => await viewModel.ContinuarCommand.ExecuteAsync(null));

		contexto.Dialogos.Errores.ShouldHaveSingleItem().Mensaje.ShouldBe("Sin conexión");
		viewModel.Tab.ShouldBe(0);
	}

	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("Sexo")]
	[InlineData("Vivienda")]
	public async Task Sin_elegir_en_los_combos_avisa_de_campos_incompletos_y_no_revienta(string combo)
	{
		// Sexo y Vivienda salen de combos que arrancan sin seleccion, asi que quedan en null. La
		// guarda original no los miraba y mas abajo se les llama .ToString(): el resultado era un
		// NullReferenceException, no el aviso de campos incompletos. Con async void ademas se perdia.
		var contexto = new Contexto();
		var viewModel = contexto.CrearRegistro();
		CompletarFormulario(viewModel);
		if (combo == "Sexo")
		{
			viewModel.InformacionPersonal.Sexo = null!;
		}
		else
		{
			viewModel.Domicilio.Vivienda = null!;
		}

		await Should.NotThrowAsync(async () => await viewModel.ContinuarCommand.ExecuteAsync(null));

		contexto.Dialogos.Advertencias.ShouldHaveSingleItem();
		contexto.Dialogos.Advertencias[0].Mensaje.ShouldContain(combo == "Sexo" ? "sexo" : "tipo de vivienda");
		await contexto.ServicioAlumnos.DidNotReceive().RegistrarAlumnoAsync(Arg.Any<RegistrarAlumnoRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Continuar_se_reevalua_cuando_cambian_los_errores_de_un_sub_ViewModel()
	{
		// CanExecuteContinuarCommand lee HasErrors de los tres sub-ViewModels. Sin la suscripción a
		// ErrorsChanged el botón conservaba el estado de la última reasignación de la propiedad.
		var contexto = new Contexto();
		var viewModel = contexto.CrearRegistro();
		viewModel.Contacto.Email = "ana@escuela.edu.ar";
		var avisos = 0;
		viewModel.ContinuarCommand.CanExecuteChanged += (_, _) => avisos++;

		// Escrito y borrado: el campo nace vacío, así que asignarle vacío no es un cambio. El formato
		// lo valida el dominio al guardar; el ViewModel sólo exige el campo.
		viewModel.Contacto.Email = string.Empty;

		avisos.ShouldBeGreaterThan(0);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void RegistrarAlumno_no_usa_MessageBox_ni_async_void_ni_construye_requests_que_descarta()
	{
		var fuente = RaizDelRepositorio.Leer("WPF_Desktop/ViewModels/Alumnos/RegistrarAlumnoViewModel.cs");

		// La guarda mira el código y no los comentarios. El <remarks> del paso 1 explica que ANTES
		// era "async void", que es información que conviene conservar: sin este filtro, documentar
		// el defecto corregido hace saltar la guarda que lo prohíbe.
		var codigo = string.Join("\n", fuente.Split('\n').Where(linea => !linea.TrimStart().StartsWith("//")));

		// "MessageBox.Show" y no "MessageBox": ShouldNotContain ignora mayusculas y chocaria con la variable local messageBoxText.
		codigo.ShouldNotContain("MessageBox.Show");
		codigo.ShouldNotContain("async void");
		codigo.ShouldNotContain("new RegistrarDomicilioRequest(");
		codigo.ShouldNotContain("new RegistrarContactoRequest(");
		codigo.ShouldNotContain("Registrar un Docente");
	}
	#endregion

	#region Encuadre etario — la franja que hace visible EdadEscolar
	/// <summary>
	/// Prepara el ViewModel como queda al llegar al paso 02: la fecha de nacimiento cargada y un
	/// curso elegido.
	/// </summary>
	/// <remarks>
	/// El curso se asigna por <c>Curso</c> y no por el índice del combo porque es lo que hace la
	/// vista, y porque asignarlo dispara <c>OnCursoChanged</c>, que es donde se rearma la franja.
	/// </remarks>
	private static RegistrarAlumnoViewModel ConUnAlumnoDe(Contexto contexto, int edad, CursoResponse curso)
	{
		var viewModel = contexto.CrearRegistro();

		// Tres días de margen para que el cumpleaños ya haya pasado y la edad sea exacta: la
		// fecha se compara contra hoy, no contra el inicio del ciclo.
		viewModel.InformacionPersonal.FechaNacimiento = DateTime.Today.AddYears(-edad).AddDays(-3);
		viewModel.Curso = new CursoViewModel(curso);

		return viewModel;
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Sin_curso_elegido_la_franja_no_dice_nada()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearRegistro();
		viewModel.InformacionPersonal.FechaNacimiento = DateTime.Today.AddYears(-12);

		viewModel.EncuadreMedicion.ShouldBeEmpty();
		viewModel.EncuadreDesvio.ShouldBeEmpty();
		viewModel.EncuadreGuia.ShouldBeEmpty();
	}

	/// <remarks>
	/// Sin fecha de nacimiento el <c>DatePicker</c> deja <c>default(DateTime)</c>, que daría una
	/// edad de más de dos mil años y una sobreedad absurda. La franja tiene que callarse, no
	/// gritar.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Sin_fecha_de_nacimiento_la_franja_no_dice_nada()
	{
		var contexto = new Contexto();

		var viewModel = contexto.CrearRegistro();
		viewModel.Curso = new CursoViewModel(contexto.Primero);

		viewModel.EncuadreMedicion.ShouldBeEmpty();
		viewModel.EncuadreGuia.ShouldBeEmpty();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Con_la_edad_esperada_mide_sin_guia()
	{
		var contexto = new Contexto();

		// 12 es la edad esperada de 1° Año de Secundaria.
		var viewModel = ConUnAlumnoDe(contexto, 12, contexto.Primero);

		viewModel.EncuadreMedicion.ShouldBe("12 años · 1° Año de Secundaria espera 12");
		viewModel.EncuadreDesvio.ShouldBe("0");

		// La guía vacía es lo que apaga la superficie de aviso en la vista.
		viewModel.EncuadreGuia.ShouldBeEmpty();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Con_la_sobreedad_tolerada_entera_todavia_no_hay_guia()
	{
		var contexto = new Contexto();

		var viewModel = ConUnAlumnoDe(contexto, 16, contexto.Primero);

		viewModel.EncuadreDesvio.ShouldBe("+4");
		viewModel.EncuadreGuia.ShouldBeEmpty();
	}

	/// <remarks>
	/// Uno de los dos casos que motivaron la regla: 18 años en primero de secundaria, +6.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Con_sobreedad_manda_a_mirar_el_legajo()
	{
		var contexto = new Contexto();

		var viewModel = ConUnAlumnoDe(contexto, 18, contexto.Primero);

		viewModel.EncuadreMedicion.ShouldBe("18 años · 1° Año de Secundaria espera 12");
		viewModel.EncuadreDesvio.ShouldBe("+6");
		viewModel.EncuadreGuia.ShouldContain("legajo");
	}

	/// <remarks>
	/// La contracara, y el motivo de que los dos desvíos no compartan texto: por debajo de lo
	/// esperado la causa probable no es una trayectoria sino un error de tipeo en la fecha.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Por_debajo_de_lo_esperado_manda_a_verificar_la_fecha()
	{
		var contexto = new Contexto();

		var viewModel = ConUnAlumnoDe(contexto, 9, contexto.Primero);

		viewModel.EncuadreDesvio.ShouldBe("-3");
		viewModel.EncuadreGuia.ShouldContain("fecha de nacimiento");
	}

	/// <remarks>
	/// <strong>Es la prueba que justifica la regla entera.</strong> La misma edad que en primero es
	/// un desvío, en un grado más alto está encuadrada: es exactamente lo que
	/// <c>AlumnoMayorDeEdadException</c> —la excepción absoluta que esta regla reemplazó— no podía
	/// expresar.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void La_misma_edad_cambia_de_veredicto_segun_el_grado()
	{
		var contexto = new Contexto();

		var enPrimero = ConUnAlumnoDe(contexto, 17, contexto.Primero);
		enPrimero.EncuadreGuia.ShouldNotBeEmpty();

		var enSegundo = ConUnAlumnoDe(contexto, 17, contexto.Segundo);
		enSegundo.EncuadreGuia.ShouldBeEmpty();
	}

	/// <remarks>
	/// El usuario puede volver con "Atrás", corregir la fecha y seguir con el curso ya elegido, así
	/// que la franja se rearma también al entrar al paso 02 y no sólo al cambiar de curso.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Volver_al_paso_02_recalcula_con_la_fecha_corregida()
	{
		var contexto = new Contexto();

		var viewModel = ConUnAlumnoDe(contexto, 18, contexto.Primero);
		viewModel.EncuadreGuia.ShouldNotBeEmpty();

		// Corrige la fecha con el curso ya elegido y vuelve al paso 02.
		viewModel.InformacionPersonal.FechaNacimiento = DateTime.Today.AddYears(-12).AddDays(-3);
		viewModel.Tab = 1;

		viewModel.EncuadreDesvio.ShouldBe("0");
		viewModel.EncuadreGuia.ShouldBeEmpty();
	}

	/// <remarks>
	/// La franja advierte y no bloquea: fijado contra el código fuente porque es la decisión que un
	/// cambio futuro podría revertir sin que ninguna aserción de estado lo note.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_encuadre_no_interviene_en_si_se_puede_guardar()
	{
		var fuente = File.ReadAllText(RutaDe("WPF_Desktop/ViewModels/Alumnos/RegistrarAlumnoViewModel.cs"));
		var guarda = fuente[fuente.IndexOf("private bool CanExecuteGuardarCommand")..];
		guarda = guarda[..guarda.IndexOf(';')];

		guarda.ShouldNotContain("Encuadre");
	}

	private static string RutaDe(string relativa)
	{
		var directorio = new DirectoryInfo(AppContext.BaseDirectory);
		while (directorio is not null && !File.Exists(Path.Combine(directorio.FullName, "EDUSIS.sln")))
		{
			directorio = directorio.Parent;
		}

		return Path.Combine(directorio!.FullName, relativa);
	}
	#endregion
}
