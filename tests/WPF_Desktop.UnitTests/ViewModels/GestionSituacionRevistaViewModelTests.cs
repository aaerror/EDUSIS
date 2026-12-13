using CommunityToolkit.Mvvm.Messaging;
using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Requests;
using Core.ServicioCatedras.DTOs.Responses;
using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.ServicioMaterias.DTOs.Responses;
using NSubstitute;
using Shouldly;
using WPF_Desktop.Store;
using WPF_Desktop.UnitTests.Dobles;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias.SituacionRevista;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Shared.Messages;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias.Catedras;
using WPF_Desktop.ViewModels.Shared.Modal;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Cubre <see cref="GestionSituacionRevistaViewModel"/> (W6.A): los seis casos de uso remapeados a
/// <see cref="IServicioCatedra"/> con el <c>CatedraID</c> de <see cref="CatedraStore"/>, la cadena de suplencias
/// (un suplente sin <c>ReemplazaA</c> no llega al servicio; titular e interino nunca envian <c>ReemplazaA</c>, porque el
/// dominio lanza <c>OcupanteConReemplazoException</c>), los nombres que trae el response y
/// el bloque "Docente en Funciones", que sigue a <c>SituacionRevistaEnFunciones</c> y no a la fila seleccionada.
/// </summary>
public class GestionSituacionRevistaViewModelTests
{
	private sealed class Contexto
	{
		public IServicioCatedra ServicioCatedra { get; } = Substitute.For<IServicioCatedra>();
		public NavegacionFalsa<GestionCatedrasViewModel> NavegarAMaterias { get; } = new();

		/// <summary>
		/// El buscador de docentes vive en el modal: la pantalla ya no busca, sólo lo abre. Esta
		/// navegación falsa es la que registra esa apertura.
		/// </summary>
		public NavegacionFalsa<BuscarViewModel> NavegarAlBuscador { get; } = new();
		public IMessenger Mensajero { get; } = new WeakReferenceMessenger();
		public DialogServiceFalso Dialogos { get; } = new();
		public CursoStore CursoStore { get; } = new();
		public MateriaStore MateriaStore { get; } = new();
		public CatedraStore CatedraStore { get; } = new();
		public BuscarContextoStore BuscarContextoStore { get; } = new();

		public Guid CatedraID { get; } = Guid.NewGuid();
		public Guid SituacionCreadaID { get; } = Guid.NewGuid();

		/// <summary>Lo que devuelve <c>ListarSituacionesRevistaAsync</c>; se puede mutar entre cargas.</summary>
		public List<SituacionRevistaResponse> Situaciones { get; } = new();

		/// <summary>Docentes cuyo nombre resuelve el servicio falso en <see cref="ConNombres"/>.</summary>
		public List<LegajoDocenteResponse> Docentes { get; } = new();

		public GestionSituacionRevistaViewModel ViewModel { get; }

		/// <param name="designacion">El docente que se viene a designar desde su ficha, si lo hay.</param>
		public Contexto(DesignacionStore? designacion = null)
		{
			MateriaStore.Materia = new MateriaSeleccionada(Guid.NewGuid(), Guid.NewGuid(), "Matematica");
			CatedraStore.Catedra = CatedraID;

			ServicioCatedra.ListarSituacionesRevistaAsync(Arg.Any<ListarSituacionesRevistaRequest>())
						   .Returns(_ => Task.FromResult<IReadOnlyCollection<SituacionRevistaResponse>>(ConNombres()));
			ServicioCatedra.DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>())
						   .Returns(Task.FromResult(SituacionCreadaID));

			ViewModel = new GestionSituacionRevistaViewModel(NavegarAMaterias,
															 NavegarAlBuscador,
															 ServicioCatedra,
															 Dialogos,
															 CursoStore,
															 MateriaStore,
															 CatedraStore,
															 BuscarContextoStore,
															 Mensajero, new SesionFalsa(),
															 designacion ?? new DesignacionStore());
		}

		/// <remarks>
		/// <paramref name="vigente"/> y <c>EsOcupante</c> los calcula Core a partir del dominio. Acá se
		/// los deriva de los mismos datos para que el fixture no se contradiga solo —una designación
		/// "Finalizado" marcada como vigente no existe—, y <paramref name="vigente"/> queda abierto
		/// para los casos que necesitan justamente esa combinación rara: aceptada pero con el período
		/// terminado, que es la que distingue vigencia real de estado.
		/// </remarks>
		public SituacionRevistaResponse Agregar(string cargo = "Titular",
												string estado = "Aceptado",
												DateTime? inicio = null,
												DateTime? fin = null,
												bool enFunciones = false,
												Guid? reemplazaA = null,
												Guid? docenteID = null,
												bool? vigente = null,
												Guid? reemplazaADocenteID = null,
												bool tieneSuplenteVigente = false)
		{
			// Misma cuenta que RangoFechas.EstaVigente: ya empezó y todavía no terminó.
			var esVigente = vigente ?? (!string.Equals(estado, "Finalizado")
										&& (inicio ?? DateTime.Today.AddDays(-30)) <= DateTime.Today
										&& (fin is null || fin >= DateTime.Today));

			var situacion = new SituacionRevistaResponse(Guid.NewGuid(),
														 CatedraID,
														 docenteID ?? Guid.NewGuid(),
														 estado,
														 cargo,
														 inicio ?? DateTime.Today.AddDays(-30),
														 fin,
														 reemplazaA,
														 enFunciones,
														 Vigente: esVigente,
														 EsOcupante: string.Equals(cargo, "Titular") || string.Equals(cargo, "Interino"),
														 ReemplazaADocenteID: reemplazaADocenteID,
														 TieneSuplenteVigente: tieneSuplenteVigente,
														 // Misma cuenta que SituacionRevista.AdmitePasarAInterino.
														 AdmitePasarAInterino: esVigente && fin is null,
														 Docente: string.Empty,
														 ReemplazaADocente: null);
			Situaciones.Add(situacion);

			return situacion;
		}

		/// <summary>
		/// Los nombres los resuelve Core en el response (con "Docente sin legajo" si no hay legajo). El
		/// servicio falso hace lo mismo con los docentes cargados por <see cref="AgregarDocente"/>.
		/// </summary>
		private List<SituacionRevistaResponse> ConNombres()
		{
			string Nombre(Guid id) => Docentes.FirstOrDefault(d => d.DocenteID == id)?.NombreCompleto ?? "Docente sin legajo";

			return Situaciones
				.Select(s => s with
				{
					Docente = Nombre(s.DocenteID),
					ReemplazaADocente = s.ReemplazaADocenteID.HasValue ? Nombre(s.ReemplazaADocenteID.Value) : null
				})
				.ToList();
		}

		public LegajoDocenteResponse AgregarDocente(Guid docenteID, string nombre)
		{
			var docente = new LegajoDocenteResponse(docenteID, nombre, "30111222", "20301112223", "L-1", DateTime.Today.AddYears(-2), null, true);
			Docentes.Add(docente);

			return docente;
		}

		/// <summary>Elige un docente de la busqueda y abre el formulario de alta (lo que hace <c>SeleccionarCommand</c>).</summary>
		public SituacionRevistaViewModel PrepararAlta(string cargo, bool enFunciones = false)
		{
			ViewModel.DocenteElegido = new DocenteElegidoMessage(Guid.NewGuid(), "Perez Juan");
			ViewModel.SeleccionarCommand.Execute(null);

			var alta = ViewModel.SituacionRevistaINSERT;
			alta.Cargo = cargo;
			alta.EnFunciones = enFunciones;

			return alta;
		}

		public SituacionRevistaViewModel Fila(Guid situacionRevistaID)
		{
			return ViewModel.DocentesEnMateria.Single(x => x.SituacionRevistaID == situacionRevistaID);
		}
	}

	#region Carga: ListarSituacionesRevistaAsync con el CatedraID del store
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Cargar_lista_las_situaciones_de_la_catedra_del_store()
	{
		var contexto = new Contexto();
		contexto.Agregar();

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		await contexto.ServicioCatedra.Received(1)
					  .ListarSituacionesRevistaAsync(Arg.Is<ListarSituacionesRevistaRequest>(r => r.CatedraID == contexto.CatedraID));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task El_comando_de_carga_del_Loaded_llega_al_servicio()
	{
		var contexto = new Contexto();
		contexto.Agregar();

		await contexto.ViewModel.CargarSituacionRevistasCommandAsync.ExecuteAsync(null);

		await contexto.ServicioCatedra.Received(1).ListarSituacionesRevistaAsync(Arg.Any<ListarSituacionesRevistaRequest>());
		contexto.ViewModel.DocentesEnMateria.Count.ShouldBe(1);
	}

	/// <summary>
	/// Una cátedra sin designaciones deja la grilla vacía y a la vista, sin interrumpir.
	/// </summary>
	/// <remarks>
	/// Antes retornaba temprano, apagaba la tarjeta entera y lo avisaba con un cartel: el estado
	/// vacío de la grilla —que ya trae su frase y dice qué hacer— era código inalcanzable, y una
	/// cátedra recién creada es el caso normal, no un problema que merezca interrumpir.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Cargar_sin_situaciones_deja_la_grilla_vacia_y_a_la_vista()
	{
		var contexto = new Contexto();

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.DocentesEnMateria.ShouldBeEmpty();
		contexto.ViewModel.HabilitarGestionSituacionRevista.ShouldBeTrue();
		contexto.ViewModel.HabilitarInfoSituacionRevista.ShouldBeTrue();
		contexto.Dialogos.Advertencias.ShouldBeEmpty();
	}
	#endregion

	#region Nombres de los docentes
	/// <summary>
	/// Los nombres llegan en el response: Core los resuelve (también los de docentes dados de baja,
	/// que el listado de activos no traía) y la pantalla ya no consulta docentes para cruzarlos.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task El_nombre_del_docente_viene_del_response()
	{
		var contexto = new Contexto();
		var conocido = Guid.NewGuid();
		contexto.AgregarDocente(conocido, "Gomez Maria");
		var situacionConocida = contexto.Agregar(docenteID: conocido);
		var situacionDesconocida = contexto.Agregar(cargo: "Interino", docenteID: Guid.NewGuid());

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.Fila(situacionConocida.SituacionRevistaID).Docente.ShouldBe("Gomez Maria");
		contexto.Fila(situacionDesconocida.SituacionRevistaID).Docente.ShouldBe("Docente sin legajo");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task El_suplente_muestra_el_nombre_de_a_quien_reemplaza()
	{
		var contexto = new Contexto();
		var titular = Guid.NewGuid();
		contexto.AgregarDocente(titular, "Ruiz Carlos");
		var designacionTitular = contexto.Agregar(docenteID: titular);
		var suplencia = contexto.Agregar(cargo: "Suplente", reemplazaA: designacionTitular.SituacionRevistaID, reemplazaADocenteID: titular);

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.Fila(suplencia.SituacionRevistaID).ReemplazaADocente.ShouldBe("Ruiz Carlos");
	}
	#endregion

	/// <summary>
	/// El combo de reemplazo no ofrece a quien ya tiene un suplente vigente.
	/// </summary>
	/// <remarks>
	/// Es la regla con la que <c>Catedra.Designar</c> rechaza una segunda suplencia sobre el mismo
	/// ausente (<c>DocenteYaReemplazadoException</c>). El combo filtraba sólo por vigencia, así que
	/// ofrecía activamente la opción que el dominio iba a rechazar.
	/// </remarks>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task SituacionesReemplazables_excluye_a_quien_ya_tiene_suplente_vigente()
	{
		var contexto = new Contexto();
		var yaReemplazado = contexto.Agregar(cargo: "Titular", tieneSuplenteVigente: true);
		var libre = contexto.Agregar(cargo: "Interino", tieneSuplenteVigente: false);

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		var reemplazables = contexto.ViewModel.SituacionesReemplazables.Select(x => x.SituacionRevistaID).ToList();
		reemplazables.ShouldNotContain(yaReemplazado.SituacionRevistaID);
		reemplazables.ShouldContain(libre.SituacionRevistaID);
	}

	#region Bloque "Docente en Funciones"
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task HabilitarDocenteEnFunciones_es_true_cuando_hay_alguien_en_funciones()
	{
		var contexto = new Contexto();
		contexto.Agregar(cargo: "Interino");
		var enFunciones = contexto.Agregar(enFunciones: true);

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeTrue();
		contexto.ViewModel.SituacionRevistaEnFunciones.ShouldNotBeNull();
		contexto.ViewModel.SituacionRevistaEnFunciones.SituacionRevistaID.ShouldBe(enFunciones.SituacionRevistaID);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task HabilitarDocenteEnFunciones_es_false_cuando_no_hay_nadie_en_funciones()
	{
		var contexto = new Contexto();
		contexto.Agregar();
		contexto.Agregar(cargo: "Interino");

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeFalse();
		contexto.ViewModel.SituacionRevistaEnFunciones.ShouldBeNull();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task HabilitarDocenteEnFunciones_sigue_a_la_presencia_de_alguien_en_funciones_entre_cargas()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar(enFunciones: true);

		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeTrue();

		// El dominio relevo al docente: la misma situacion sigue vigente pero ya no esta en funciones.
		contexto.Situaciones.Clear();
		contexto.Situaciones.Add(titular with { EnFunciones = false });

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeFalse();
		contexto.ViewModel.SituacionRevistaEnFunciones.ShouldBeNull();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Cargar_sin_situaciones_despues_de_haber_tenido_a_alguien_en_funciones_apaga_el_bloque()
	{
		var contexto = new Contexto();
		contexto.Agregar(enFunciones: true);
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeTrue();

		contexto.Situaciones.Clear();
		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeFalse();
		contexto.ViewModel.SituacionRevistaEnFunciones.ShouldBeNull();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Seleccionar_otra_fila_no_cambia_lo_que_muestra_el_bloque_de_docente_en_funciones()
	{
		var contexto = new Contexto();
		var enFunciones = contexto.Agregar(enFunciones: true);
		var otra = contexto.Agregar(cargo: "Interino");
		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(otra.SituacionRevistaID);

		contexto.ViewModel.SituacionRevistaEnFunciones.SituacionRevistaID.ShouldBe(enFunciones.SituacionRevistaID);
		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Deseleccionar_la_grilla_no_apaga_ni_vacia_el_bloque_de_docente_en_funciones()
	{
		var contexto = new Contexto();
		var enFunciones = contexto.Agregar(enFunciones: true);
		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.SituacionRevistaUPDATE = null;

		contexto.ViewModel.SituacionRevistaEnFunciones.ShouldNotBeNull();
		contexto.ViewModel.SituacionRevistaEnFunciones.SituacionRevistaID.ShouldBe(enFunciones.SituacionRevistaID);
		contexto.ViewModel.HabilitarDocenteEnFunciones.ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Despues_de_cargar_la_grilla_queda_preseleccionada_la_fila_en_funciones()
	{
		var contexto = new Contexto();
		var enFunciones = contexto.Agregar(enFunciones: true);
		contexto.Agregar(cargo: "Interino");

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.SituacionRevistaUPDATE.ShouldNotBeNull();
		contexto.ViewModel.SituacionRevistaUPDATE.SituacionRevistaID.ShouldBe(enFunciones.SituacionRevistaID);
	}
	#endregion

	#region Buscador de docentes en el modal
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Designar_docente_abre_el_buscador_en_el_modal()
	{
		var contexto = new Contexto();

		contexto.ViewModel.RegistrarCommand.Execute("SituacionRevista");

		contexto.ViewModel.HabilitarInsert.ShouldBeTrue();
		contexto.NavegarAlBuscador.Llamadas.ShouldBe(1);
	}

	/// <summary>
	/// El docente que llega del modal tiene que dejar el formulario de alta igual que lo dejaba el
	/// buscador propio de la pantalla: con la situación de revista nueva ya creada a su nombre.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void El_docente_elegido_en_el_modal_abre_el_alta_a_su_nombre()
	{
		var contexto = new Contexto();
		contexto.ViewModel.RegistrarCommand.Execute("SituacionRevista");
		var docenteID = Guid.NewGuid();
		contexto.Mensajero.Send(new DocenteElegidoMessage(docenteID, "Luna, Juan"));

		contexto.ViewModel.HabilitarNuevaSituacionRevista.ShouldBeTrue();
		contexto.ViewModel.SituacionRevistaINSERT.ShouldNotBeNull();
		contexto.ViewModel.SituacionRevistaINSERT.DocenteID.ShouldBe(docenteID);
		contexto.ViewModel.SituacionRevistaINSERT.Docente.ShouldBe("Luna, Juan");
	}

	/// <summary>
	/// Desde la ficha del docente: al cargar la cátedra, el alta ya está abierta a su nombre, sin
	/// buscador, y una recarga posterior no la vuelve a abrir.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task El_docente_que_viene_de_su_ficha_abre_el_alta_al_cargar_y_una_sola_vez()
	{
		var docenteID = Guid.NewGuid();
		var designacion = new DesignacionStore { DocenteID = docenteID, NombreCompleto = "Luna, Ana" };
		var contexto = new Contexto(designacion);

		designacion.DocenteID.ShouldBeNull();

		await contexto.ViewModel.CargarSituacionRevistasCommandAsync.ExecuteAsync(null);

		contexto.ViewModel.SituacionRevistaINSERT.ShouldNotBeNull();
		contexto.ViewModel.SituacionRevistaINSERT.DocenteID.ShouldBe(docenteID);
		contexto.ViewModel.SituacionRevistaINSERT.Docente.ShouldBe("Luna, Ana");
		contexto.NavegarAlBuscador.Llamadas.ShouldBe(0);
	}
	#endregion

	#region Suplencias: quien es reemplazable
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task SituacionesReemplazables_tiene_solo_las_situaciones_vigentes_de_la_catedra()
	{
		var contexto = new Contexto();
		var hoy = DateTime.Today;
		var indeterminada = contexto.Agregar(cargo: "Titular", inicio: hoy.AddDays(-30), fin: null);
		var vigenteHastaHoy = contexto.Agregar(cargo: "Suplente", inicio: hoy.AddDays(-2), fin: hoy, reemplazaA: indeterminada.SituacionRevistaID);
		var vencida = contexto.Agregar(cargo: "Interino", inicio: hoy.AddDays(-30), fin: hoy.AddDays(-1));
		var finalizada = contexto.Agregar(cargo: "Titular", estado: "Finalizado", inicio: hoy.AddDays(-60), fin: hoy);

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		var ids = contexto.ViewModel.SituacionesReemplazables.Select(x => x.SituacionRevistaID).ToList();
		ids.ShouldContain(indeterminada.SituacionRevistaID);
		ids.ShouldContain(vigenteHastaHoy.SituacionRevistaID);
		ids.ShouldNotContain(vencida.SituacionRevistaID);
		ids.ShouldNotContain(finalizada.SituacionRevistaID);
		contexto.ViewModel.SituacionesReemplazables.ShouldAllBe(x => x.CatedraID == contexto.CatedraID);
	}

	// El hallazgo R6-1 quedo corregido: EsVigente ya exige FechaInicio <= hoy, replicando RangoFechas.HaIniciado.
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task SituacionesReemplazables_excluye_las_designaciones_que_todavia_no_empezaron()
	{
		var contexto = new Contexto();
		var futura = contexto.Agregar(cargo: "Titular", inicio: DateTime.Today.AddDays(10), fin: null);

		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.SituacionesReemplazables.Select(x => x.SituacionRevistaID).ShouldNotContain(futura.SituacionRevistaID);
	}

	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("Suplente", true)]
	[InlineData("Titular", false)]
	[InlineData("Interino", false)]
	public void HabilitarReemplazaA_solo_es_true_para_el_cargo_Suplente(string cargo, bool esperado)
	{
		var contexto = new Contexto();

		contexto.PrepararAlta(cargo);

		contexto.ViewModel.HabilitarReemplazaA.ShouldBe(esperado);
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Cambiar_el_cargo_de_Suplente_a_Titular_descarta_el_ReemplazaA_elegido()
	{
		var contexto = new Contexto();
		var alta = contexto.PrepararAlta("Suplente");
		alta.ReemplazaA = Guid.NewGuid();

		alta.Cargo = "Titular";

		contexto.ViewModel.HabilitarReemplazaA.ShouldBeFalse();
		alta.ReemplazaA.ShouldBeNull();
	}
	#endregion

	#region Designar: DesignarDocenteAsync y la cadena de suplencias
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Designar_un_titular_llega_a_DesignarDocenteAsync_con_el_CatedraID_del_store_y_sin_ReemplazaA()
	{
		var contexto = new Contexto();
		var alta = contexto.PrepararAlta("Titular");

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarDocenteAsync(Arg.Is<DesignarDocenteRequest>(r =>
			r.CatedraID == contexto.CatedraID &&
			r.DocenteID == alta.DocenteID &&
			r.Cargo == "Titular" &&
			r.ReemplazaA == null));
		contexto.Dialogos.Errores.ShouldBeEmpty();
	}

	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("Titular")]
	[InlineData("Interino")]
	public async Task ReemplazaA_no_viaja_cuando_el_cargo_es_titular_o_interino_aunque_haya_quedado_cargado(string cargo)
	{
		var contexto = new Contexto();
		var alta = contexto.PrepararAlta(cargo);

		// Estado residual: el usuario eligio un reemplazo y despues cambio de cargo, o algo lo escribio directo.
		alta.ReemplazaA = Guid.NewGuid();

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarDocenteAsync(Arg.Is<DesignarDocenteRequest>(r =>
			r.Cargo == cargo &&
			r.ReemplazaA == null));
	}

	/// <summary>
	/// El dominio rechaza un titular con fecha de fin —<c>TitularConFechaFinalizacionException</c>—
	/// porque se designa por tiempo indeterminado. El campo ya no se dibuja para ese cargo, pero el
	/// valor puede quedar de un cargo elegido antes: lo que el formulario no muestra no viaja.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task La_fecha_de_fin_no_viaja_cuando_el_cargo_es_titular_aunque_haya_quedado_cargada()
	{
		var contexto = new Contexto();
		var alta = contexto.PrepararAlta("Titular");

		// Estado residual: se eligió Interino, se puso el término y después se volvió a Titular.
		alta.FechaFin = DateTime.Today.AddMonths(3);

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarDocenteAsync(Arg.Is<DesignarDocenteRequest>(r =>
			r.Cargo == "Titular" &&
			r.FechaFin == null));
		contexto.Dialogos.Errores.ShouldBeEmpty();
	}

	/// <summary>Y para los dos cargos temporales sí viaja: es obligatoria.</summary>
	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("Interino")]
	[InlineData("Suplente")]
	public async Task La_fecha_de_fin_viaja_cuando_el_cargo_la_exige(string cargo)
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();

		var alta = contexto.PrepararAlta(cargo);
		var termino = DateTime.Today.AddMonths(3);
		alta.FechaFin = termino;
		alta.ReemplazaA = titular.SituacionRevistaID;

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarDocenteAsync(Arg.Is<DesignarDocenteRequest>(r =>
			r.Cargo == cargo &&
			r.FechaFin == termino));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Designar_un_suplente_sin_ReemplazaA_no_llega_al_servicio_y_se_avisa_por_dialogo()
	{
		var contexto = new Contexto();
		contexto.PrepararAlta("Suplente");

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.DidNotReceive().DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>());
		await contexto.ServicioCatedra.DidNotReceive().PonerEnFuncionesAsync(Arg.Any<PonerEnFuncionesRequest>());
		contexto.Dialogos.Advertencias.Count.ShouldBe(1);
		contexto.Dialogos.Advertencias[0].Mensaje.ShouldContain("reemplaza");
		contexto.Dialogos.Errores.ShouldBeEmpty();
		contexto.Dialogos.Confirmaciones.ShouldBeEmpty();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Designar_un_suplente_con_ReemplazaA_envia_el_reemplazo_elegido()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		var alta = contexto.PrepararAlta("Suplente");
		alta.ReemplazaA = titular.SituacionRevistaID;

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarDocenteAsync(Arg.Is<DesignarDocenteRequest>(r =>
			r.CatedraID == contexto.CatedraID &&
			r.Cargo == "Suplente" &&
			r.ReemplazaA == titular.SituacionRevistaID));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	/// <remarks>
	/// Antes eran dos llamadas (designar y después poner en funciones) y, si fallaba la segunda,
	/// la designación quedaba guardada sin el docente en el aula. Ahora es un solo caso de uso atómico.
	/// </remarks>
	public async Task Designar_con_EnFunciones_usa_el_caso_de_uso_atomico_y_no_encadena_dos_llamadas()
	{
		var contexto = new Contexto();
		contexto.PrepararAlta("Titular", enFunciones: true);

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarYPonerEnFuncionesAsync(Arg.Is<DesignarDocenteRequest>(r =>
			r.CatedraID == contexto.CatedraID &&
			r.Cargo == "Titular"));
		await contexto.ServicioCatedra.DidNotReceive().DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>());
		await contexto.ServicioCatedra.DidNotReceive().PonerEnFuncionesAsync(Arg.Any<PonerEnFuncionesRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Designar_sin_EnFunciones_sólo_designa()
	{
		var contexto = new Contexto();
		contexto.PrepararAlta("Titular", enFunciones: false);

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.Received(1).DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>());
		await contexto.ServicioCatedra.DidNotReceive().DesignarYPonerEnFuncionesAsync(Arg.Any<DesignarDocenteRequest>());
		await contexto.ServicioCatedra.DidNotReceive().PonerEnFuncionesAsync(Arg.Any<PonerEnFuncionesRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_el_servicio_rechaza_la_designacion_el_error_se_muestra_y_no_se_propaga()
	{
		var contexto = new Contexto();
		contexto.PrepararAlta("Titular");
		contexto.ServicioCatedra.DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>())
				.Returns(Task.FromException<Guid>(new InvalidOperationException("Cargo ocupado")));

		await Should.NotThrowAsync(async () =>
		{
			await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");
		});

		contexto.Dialogos.Errores.Count.ShouldBe(1);
		contexto.Dialogos.Errores[0].Mensaje.ShouldBe("Cargo ocupado");
		await contexto.ServicioCatedra.DidNotReceive().PonerEnFuncionesAsync(Arg.Any<PonerEnFuncionesRequest>());
	}

	// Un rechazo se corrige cambiando el cargo: cerrar el formulario obligaba a volver a buscar al docente.
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_el_servicio_rechaza_la_designacion_el_formulario_queda_abierto_con_lo_cargado()
	{
		var contexto = new Contexto();
		var alta = contexto.PrepararAlta("Titular");
		contexto.ServicioCatedra.DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>())
				.Returns(Task.FromException<Guid>(new InvalidOperationException("Cargo ocupado")));

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		contexto.ViewModel.HabilitarNuevaSituacionRevista.ShouldBeTrue();
		contexto.ViewModel.SituacionRevistaINSERT.ShouldBeSameAs(alta);
		alta.Cargo.ShouldBe("Titular");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_la_designacion_se_guarda_el_formulario_se_cierra()
	{
		var contexto = new Contexto();
		contexto.PrepararAlta("Titular");

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		contexto.ViewModel.HabilitarNuevaSituacionRevista.ShouldBeFalse();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Designar_no_se_habilita_hasta_elegir_el_cargo()
	{
		var contexto = new Contexto();
		var alta = contexto.PrepararAlta(cargo: "");

		contexto.ViewModel.GuardarCommand.CanExecute("Insert").ShouldBeFalse();

		alta.Cargo = "Titular";

		contexto.ViewModel.GuardarCommand.CanExecute("Insert").ShouldBeTrue();
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Si_el_usuario_no_confirma_la_designacion_no_se_llama_al_servicio()
	{
		var contexto = new Contexto();
		contexto.PrepararAlta("Titular");
		contexto.Dialogos.RespuestaDeConfirmacion = false;

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Insert");

		await contexto.ServicioCatedra.DidNotReceive().DesignarDocenteAsync(Arg.Any<DesignarDocenteRequest>());
	}
	#endregion

	#region Los otros casos de uso remapeados
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Poner_en_funciones_llega_a_PonerEnFuncionesAsync_con_la_situacion_seleccionada()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Docente");

		await contexto.ServicioCatedra.Received(1).PonerEnFuncionesAsync(Arg.Is<PonerEnFuncionesRequest>(r =>
			r.CatedraID == contexto.CatedraID &&
			r.SituacionRevistaID == titular.SituacionRevistaID));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Poner_en_funciones_sin_confirmacion_no_llama_al_servicio()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);
		contexto.Dialogos.RespuestaDeConfirmacion = false;

		await contexto.ViewModel.GuardarCommand.ExecuteAsync("Docente");

		await contexto.ServicioCatedra.DidNotReceive().PonerEnFuncionesAsync(Arg.Any<PonerEnFuncionesRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Relevar_de_funciones_llega_a_RelevarDeFuncionesAsync_con_el_CatedraID_del_store()
	{
		var contexto = new Contexto();
		var enFunciones = contexto.Agregar(enFunciones: true);
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(enFunciones.SituacionRevistaID);

		await contexto.ViewModel.EditarCommand.ExecuteAsync("Docente");

		await contexto.ServicioCatedra.Received(1).RelevarDeFuncionesAsync(Arg.Is<RelevarDeFuncionesRequest>(r => r.CatedraID == contexto.CatedraID));
	}

	/// <summary>
	/// EL TÉRMINO ES EL QUE SE ELIGIÓ, NO HOY. El comando mandaba <c>DateTime.Today</c>, que cierra
	/// la designación en el acto en lugar de agendarle un vencimiento.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Pasar_a_interino_llega_a_PasarAInterinoAsync_con_el_termino_elegido()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);

		var termino = DateTime.Today.AddMonths(4);
		contexto.ViewModel.TerminoDeLaDesignacion = termino;

		await contexto.ViewModel.EditarCommand.ExecuteAsync("Interino");

		await contexto.ServicioCatedra.Received(1).PasarAInterinoAsync(Arg.Is<PasarAInterinoRequest>(r =>
			r.CatedraID == contexto.CatedraID &&
			r.SituacionRevistaID == titular.SituacionRevistaID &&
			r.FechaFin == termino));
	}

	/// <summary>
	/// Sin término el dominio tira <c>ArgumentException</c>: el botón no puede abrir su confirmación
	/// para reventar después.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Sin_termino_elegido_el_pase_a_interino_no_se_habilita()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);

		// La designación admite término —es un titular vigente—, pero la fecha todavía no está.
		contexto.ViewModel.PuedePasarAInterino.ShouldBeTrue();
		contexto.ViewModel.EditarCommand.CanExecute("Interino").ShouldBeFalse();

		await contexto.ViewModel.EditarCommand.ExecuteAsync("Interino");

		await contexto.ServicioCatedra.DidNotReceive().PasarAInterinoAsync(Arg.Any<PasarAInterinoRequest>());
	}

	/// <summary>
	/// Una designación que ya es temporal —interino o suplente— se va por
	/// <c>CargoConFechaFinalizacionException</c>: el campo de fecha ni siquiera se dibuja.
	/// </summary>
	[Theory]
	[Trait("Categoria", "Unidad")]
	[InlineData("Interino")]
	[InlineData("Suplente")]
	public async Task Una_designacion_que_ya_tiene_termino_no_admite_el_pase_a_interino(string cargo)
	{
		var contexto = new Contexto();
		var temporal = contexto.Agregar(cargo: cargo, fin: DateTime.Today.AddMonths(2));
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(temporal.SituacionRevistaID);

		contexto.ViewModel.PuedePasarAInterino.ShouldBeFalse();
	}

	/// <summary>
	/// El término es de la designación elegida. Si sobrevive al cambio de fila, la fecha que se puso
	/// mirando a una designación viaja en el request de otra.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Cambiar_de_designacion_descarta_el_termino_elegido()
	{
		var contexto = new Contexto();
		var primera = contexto.Agregar();
		var segunda = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(primera.SituacionRevistaID);
		contexto.ViewModel.TerminoDeLaDesignacion = DateTime.Today.AddMonths(4);

		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(segunda.SituacionRevistaID);

		contexto.ViewModel.TerminoDeLaDesignacion.ShouldBeNull();
	}

	/// <summary>
	/// Las dos cotas del calendario salen del dominio: posterior a hoy —<c>PasarAInterinoHasta</c>— y
	/// no anterior al inicio —<c>RangoFechas</c>—.
	/// </summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task El_primer_termino_posible_es_manana_o_el_inicio_si_la_designacion_no_empezo()
	{
		var contexto = new Contexto();
		var enCurso = contexto.Agregar(inicio: DateTime.Today.AddDays(-30));
		var futura = contexto.Agregar(inicio: DateTime.Today.AddDays(20), vigente: false);
		await contexto.ViewModel.CargarSituacionRevistasAsync();

		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(enCurso.SituacionRevistaID);
		contexto.ViewModel.PrimerTerminoPosible.ShouldBe(DateTime.Today.AddDays(1));

		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(futura.SituacionRevistaID);
		contexto.ViewModel.PrimerTerminoPosible.ShouldBe(DateTime.Today.AddDays(20));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Finalizar_designacion_llega_a_FinalizarDesignacionAsync_con_la_situacion_seleccionada()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);

		await contexto.ViewModel.EliminarCommand.ExecuteAsync("Docente");

		await contexto.ServicioCatedra.Received(1).FinalizarDesignacionAsync(Arg.Is<FinalizarDesignacionRequest>(r =>
			r.CatedraID == contexto.CatedraID &&
			r.SituacionRevistaID == titular.SituacionRevistaID));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Finalizar_designacion_sin_confirmacion_no_llama_al_servicio()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);
		contexto.Dialogos.RespuestaDeConfirmacion = false;

		await contexto.ViewModel.EliminarCommand.ExecuteAsync("Docente");

		await contexto.ServicioCatedra.DidNotReceive().FinalizarDesignacionAsync(Arg.Any<FinalizarDesignacionRequest>());
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task El_texto_de_finalizar_habla_de_finalizar_y_no_de_eliminar_definitivamente()
	{
		var contexto = new Contexto();
		var titular = contexto.Agregar();
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(titular.SituacionRevistaID);

		await contexto.ViewModel.EliminarCommand.ExecuteAsync("Docente");

		// El diálogo pasó a nombrar la acción y su consecuencia en lugar de titularse con el
		// nombre de la operación: el verbo del botón es el mismo que el de la pantalla.
		var solicitud = contexto.Dialogos.Solicitudes.ShouldHaveSingleItem();
		solicitud.Titulo.ShouldStartWith("Finalizar la designación");
		solicitud.VerboDeAccion.ShouldBe("Finalizar designación");
		solicitud.Titulo.ShouldNotContain("definitivamente");
		solicitud.Consecuencia.ShouldNotContain("definitivamente");
		solicitud.Consecuencia.ShouldContain("deja de estar vigente");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public async Task Un_error_del_servicio_al_relevar_se_muestra_y_no_se_propaga()
	{
		var contexto = new Contexto();
		var enFunciones = contexto.Agregar(enFunciones: true);
		await contexto.ViewModel.CargarSituacionRevistasAsync();
		contexto.ViewModel.SituacionRevistaUPDATE = contexto.Fila(enFunciones.SituacionRevistaID);
		contexto.ServicioCatedra.RelevarDeFuncionesAsync(Arg.Any<RelevarDeFuncionesRequest>())
				.Returns(Task.FromException(new InvalidOperationException("Sin docente")));

		await Should.NotThrowAsync(async () =>
		{
			await contexto.ViewModel.EditarCommand.ExecuteAsync("Docente");
		});

		contexto.Dialogos.Errores.Count.ShouldBe(1);
		contexto.Dialogos.Errores[0].Mensaje.ShouldBe("Sin docente");
	}
	#endregion

	#region Navegacion
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Volver_navega_una_vez_con_el_servicio_inyectado()
	{
		var contexto = new Contexto();

		contexto.ViewModel.NavigationCommand.Execute("Materias");

		contexto.NavegarAMaterias.Llamadas.ShouldBe(1);
	}
	#endregion
}
