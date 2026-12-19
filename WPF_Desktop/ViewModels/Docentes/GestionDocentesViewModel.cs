using WPF_Desktop.Security;
using Domain.Usuarios;
using Core.Shared.Seguridad;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.ServicioDocentes;
using Core.ServicioCatedras;
using Core.Shared.Catalogos;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Data;
using System;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using WPF_Desktop.ViewModels.Docentes.Puestos;

namespace WPF_Desktop.ViewModels.Docentes;

internal partial class GestionDocentesViewModel : ObservableValidator
{
	private readonly ISesionActual _sesion;

	#region Servicios
	private readonly IServicioDocente _servicioDocentes;
	private readonly IServicioCatedra _servicioCatedra;
	private readonly IDialogService _dialogService;
	#endregion

	#region NavigationService
	private readonly INavigationService _registrarDocenteNavigationService;
	private readonly INavigationService _perfilDocenteNavigationService;
	private readonly INavigationService _gestionPuestosNavigationService;
	private readonly INavigationService _gestionLicenciasNavigationService;
	private readonly INavigationService _catedrasSinDocenteNavigationService;
	#endregion

	/// <summary>
	/// Cuántas cátedras no tienen a nadie frente al curso. El indicador del índice se muestra sólo si
	/// hay alguna y lleva al listado (CORE-40).
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HayCatedrasSinDocente))]
	[NotifyPropertyChangedFor(nameof(LeyendaCatedrasSinDocente))]
	private int _catedrasSinDocente;

	public bool HayCatedrasSinDocente => CatedrasSinDocente > 0;

	public string LeyendaCatedrasSinDocente =>
		CatedrasSinDocente is 1
			? "1 cátedra sin docente en funciones"
			: $"{CatedrasSinDocente} cátedras sin docente en funciones";

	/// <summary>
	/// Panel de alertas (UI-84): sólo las que tienen algún docente. Se carga aparte del listado y,
	/// como el indicador de cátedras, un fallo lo deja vacío sin estorbar al índice.
	/// </summary>
	public ObservableCollection<AlertaDocentesViewModel> Alertas { get; } = new();

	public bool HayAlertas => Alertas.Count > 0;

	/// <summary>Lo que ya está atrasado.</summary>
	public IReadOnlyList<AlertaDocentesViewModel> AlertasUrgentes => Alertas.Where(x => x.EsUrgente).ToList();
	public bool HayAlertasUrgentes => AlertasUrgentes.Count > 0;

	/// <summary>Lo que se anticipa y todavía no exige nada.</summary>
	public IReadOnlyList<AlertaDocentesViewModel> AlertasPrevistas => Alertas.Where(x => !x.EsUrgente).ToList();
	public bool HayAlertasPrevistas => AlertasPrevistas.Count > 0;

	/// <summary>
	/// La alerta que filtra el índice, o ninguna. Sólo cubre docentes activos: aplicarla sale de
	/// "Desafectados", y elegir "Desafectados" la quita.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HayAlertaAplicada))]
	[NotifyCanExecuteChangedFor(nameof(QuitarAlertaCommand))]
	private AlertaDocentesViewModel? _alertaAplicada;

	public bool HayAlertaAplicada => AlertaAplicada is not null;

	private LegajoStore _perfilBuscadoStore;

	/// <summary>
	/// Texto del filtro: nombre, legajo, DNI o CUIL. No lleva <c>[Required]</c>: la pantalla arranca
	/// con el listado completo y el filtro es opcional.
	/// </summary>
	/// <remarks>
	/// El atributo anterior tenía un efecto que no se veía venir: con el campo vacío
	/// —es decir, al abrir la pantalla— <c>HasErrors</c> quedaba en <c>true</c>, y como
	/// <c>CanExecuteBuscarCommand</c> era <c>!HasErrors</c>, el botón de buscar nacía
	/// deshabilitado. Había que escribir algo para poder hacer cualquier cosa.
	/// </remarks>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(LimpiarFiltroCommand))]
	private string _termino = string.Empty;

	public const string TODAS = "Todas";
	public const string ACTIVOS = "Activos";
	public const string EN_EJERCICIO = "En ejercicio";
	public const string PENDIENTE = "Pendiente";
	public const string DESAFECTADOS = "Desafectados";

	public IReadOnlyList<string> OpcionesDePosicion { get; } = new[] { TODAS }.Concat(Catalogo.Posiciones).ToList();

	/// <summary>
	/// "Desafectados" es el único que sale del personal activo. Se cargan siempre y se filtran en
	/// memoria: antes el listado traía sólo activos y un desafectado no tenía cómo encontrarse.
	/// </summary>
	public IReadOnlyList<string> OpcionesDeEstado { get; } = new[] { ACTIVOS, EN_EJERCICIO, PENDIENTE, DESAFECTADOS };

	/// <summary>
	/// Posición y estado se cumplen en el MISMO puesto: "Preceptor pendiente" no trae al profesor en
	/// ejercicio que además espera un cargo de auxiliar.
	/// </summary>
	[ObservableProperty]
	private string _posicionFiltrada = TODAS;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PuedeFiltrarPorPosicion))]
	private string _estadoFiltrado = ACTIVOS;

	private bool VeDesafectados => EstadoFiltrado == DESAFECTADOS;

	/// <summary>La baja cierra los puestos: por posición, los desafectados darían siempre vacío.</summary>
	public bool PuedeFiltrarPorPosicion => !VeDesafectados;

	public const string ORDEN_APELLIDO_ASCENDENTE = "Apellido (A a Z)";
	public const string ORDEN_APELLIDO_DESCENDENTE = "Apellido (Z a A)";
	public const string ORDEN_LEGAJO_ASCENDENTE = "Legajo (menor a mayor)";
	public const string ORDEN_LEGAJO_DESCENDENTE = "Legajo (mayor a menor)";

	public IReadOnlyList<string> OpcionesDeOrden { get; } = new[]
	{
		ORDEN_APELLIDO_ASCENDENTE,
		ORDEN_APELLIDO_DESCENDENTE,
		ORDEN_LEGAJO_ASCENDENTE,
		ORDEN_LEGAJO_DESCENDENTE
	};

	/// <summary>
	/// Criterio y sentido del índice en un solo valor. Va en un selector y no en los encabezados de
	/// las columnas porque la plantilla <c>Lista.Indice</c> no los dibuja.
	/// </summary>
	[ObservableProperty]
	private string _ordenElegido = ORDEN_APELLIDO_ASCENDENTE;

	[ObservableProperty]
	private bool _cargando;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(DesafectarCommand))]
	[NotifyCanExecuteChangedFor(nameof(ReactivarCommand))]
	[NotifyCanExecuteChangedFor(nameof(EliminarCommand))]
	[NotifyCanExecuteChangedFor(nameof(NavigationCommand))]
	private LegajoDocenteViewModel? _legajoDocenteSeleccionado;

	[ObservableProperty]
	private ObservableCollection<LegajoDocenteViewModel> _legajosDocentes = new();

	/// <summary>
	/// Vista filtrada del listado. El filtro se aplica en memoria sobre lo ya cargado, así
	/// que responde a cada tecla sin ir a la base.
	/// </summary>
	public ICollectionView DocentesFiltrados { get; }

	/// <summary>Resumen del índice: "24 docentes" o "3 de 24".</summary>
	public string Resumen
	{
		get
		{
			// El total es el del alcance elegido: contar a los desafectados entre los activos haría
			// leer "3 de 30" sin ningún filtro puesto.
			int total = LegajosDocentes.Count(x => x.EstaActivo != VeDesafectados);
			if (total is 0)
			{
				return Cargando ? "Cargando…" : (VeDesafectados ? "Sin desafectados" : "Sin docentes activos");
			}

			string unidad = VeDesafectados ? "desafectado" : "docente";

			int visibles = 0;
			foreach (var _ in DocentesFiltrados)
			{
				visibles++;
			}

			return visibles == total
				? $"{total} {unidad}{(total is 1 ? string.Empty : "s")}"
				: $"{visibles} de {total}";
		}
	}

	#region Commands
	public IRelayCommand RegistrarCommand { get; }
	public IAsyncRelayCommand CargarCommandAsync { get; }
	public IAsyncRelayCommand DesafectarCommand { get; }
	public IAsyncRelayCommand ReactivarCommand { get; }
	public IAsyncRelayCommand EliminarCommand { get; }
	public IRelayCommand NavigationCommand { get; }
	public IRelayCommand VerCatedrasSinDocenteCommand { get; }
	public IRelayCommand<AlertaDocentesViewModel> AplicarAlertaCommand { get; }
	public IRelayCommand QuitarAlertaCommand { get; }
	public IRelayCommand LimpiarFiltroCommand { get; }
	public IRelayCommand QuitarFiltrosCommand { get; }
	#endregion


	public GestionDocentesViewModel(IServicioDocente servicioDocentes,
									IDialogService dialogService,
									INavigationService<RegistrarDocenteViewModel> registrarDocenteNavigationService,
									INavigationService<PerfilDocenteViewModel> perfilDocenteNavigationService,
									INavigationService<GestionPuestosViewModel> gestionPuestoNavigationService,
									INavigationService<GestionLicenciasViewModel> gestionLicenciasNavigationService,
									INavigationService<CatedrasSinDocenteViewModel> catedrasSinDocenteNavigationService,
									IServicioCatedra servicioCatedra,
									LegajoStore perfilBuscadoStore, ISesionActual sesion)
	{
		_sesion = sesion;
		_servicioDocentes = servicioDocentes;
		_servicioCatedra = servicioCatedra;
		_dialogService = dialogService;
		_registrarDocenteNavigationService = registrarDocenteNavigationService;
		_perfilDocenteNavigationService = perfilDocenteNavigationService;
		_gestionPuestosNavigationService = gestionPuestoNavigationService;
		_gestionLicenciasNavigationService = gestionLicenciasNavigationService;
		_catedrasSinDocenteNavigationService = catedrasSinDocenteNavigationService;
		_perfilBuscadoStore = perfilBuscadoStore;

		VerCatedrasSinDocenteCommand = new RelayCommand(_catedrasSinDocenteNavigationService.Navigate, () => HayCatedrasSinDocente);
		AplicarAlertaCommand = new RelayCommand<AlertaDocentesViewModel>(ExecuteAplicarAlertaCommand);
		QuitarAlertaCommand = new RelayCommand(() => AlertaAplicada = null, () => HayAlertaAplicada);

		DocentesFiltrados = CollectionViewSource.GetDefaultView(LegajosDocentes);
		DocentesFiltrados.Filter = CoincideConFiltro;
		AplicarOrden();

		LimpiarFiltroCommand = new RelayCommand(() => Termino = string.Empty, () => !string.IsNullOrEmpty(Termino));
		QuitarFiltrosCommand = new RelayCommand(ExecuteQuitarFiltrosCommand, () => HayFiltros);

		RegistrarCommand = new RelayCommand<string>(_ => _registrarDocenteNavigationService.Navigate(), _sesion.Permite<string>(Permiso.GestionarDocentes));
		CargarCommandAsync = new AsyncRelayCommand(ExecuteCargarCommandAsync);
		DesafectarCommand = new AsyncRelayCommand(ExecuteDesafectarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteDesafectarCommand));
		ReactivarCommand = new AsyncRelayCommand(ExecuteReactivarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteReactivarCommand));
		EliminarCommand = new AsyncRelayCommand(ExecuteEliminarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteEliminarCommand));
		NavigationCommand = new RelayCommand<string>(ExecuteNavigationCommand, CanExecuteNavigationCommand);
	}

	#region Filtro
	/// <summary>
	/// Coincidencia por nombre, legajo, DNI o CUIL, sin distinguir mayúsculas: el personal de
	/// secretaría busca tanto por apellido como por número de legajo, y el CUIL es el dato con que
	/// llegan las notificaciones de la obra social y de la caja.
	/// </summary>
	private bool CoincideConFiltro(object item)
	{
		if (item is not LegajoDocenteViewModel docente)
		{
			return false;
		}

		if (docente.EstaActivo == VeDesafectados)
		{
			return false;
		}

		if (AlertaAplicada is not null && !AlertaAplicada.Docentes.Contains(docente.DocenteID))
		{
			return false;
		}

		if (!TienePuestoFiltrado(docente))
		{
			return false;
		}

		if (string.IsNullOrWhiteSpace(Termino))
		{
			return true;
		}

		string filtro = Termino.Trim();
		// El CUIL se escribe con o sin guiones: se compara sin ellos.
		string sinGuiones = filtro.Replace("-", string.Empty);

		return docente.NombreCompleto.Contains(filtro, StringComparison.OrdinalIgnoreCase)
			|| docente.Legajo.Contains(filtro, StringComparison.OrdinalIgnoreCase)
			|| docente.DocumentoNacionalIdentidad.Contains(filtro, StringComparison.OrdinalIgnoreCase)
			|| (sinGuiones.Length > 0 && docente.CodigoUnicoIdentificacionLaboral.Contains(sinGuiones, StringComparison.OrdinalIgnoreCase));
	}

	private bool TienePuestoFiltrado(LegajoDocenteViewModel docente)
	{
		if (PosicionFiltrada == TODAS && EstadoFiltrado is (ACTIVOS or DESAFECTADOS))
		{
			return true;
		}

		string? estado = EstadoFiltrado switch
		{
			EN_EJERCICIO => EstadosDePuesto.Activo,
			PENDIENTE => EstadosDePuesto.Pendiente,
			_ => null
		};

		return docente.Puestos.Any(x => (PosicionFiltrada == TODAS || x.Posicion == PosicionFiltrada)
									 && (estado is null || x.Estado == estado));
	}

	/// <summary>
	/// Qué dice la lista vacía. "No coincide con el filtro" sin ningún docente cargado mandaba a
	/// revisar un filtro que no tenía la culpa.
	/// </summary>
	public string MensajeListaVacia =>
		LegajosDocentes.Count == 0
			? "Todavía no hay docentes registrados."
			: LegajosDocentes.Any(x => x.EstaActivo != VeDesafectados)
				? "Ningún docente coincide con el filtro."
				: VeDesafectados
					? "No hay docentes desafectados."
					: "No hay docentes activos: los desafectados se ven eligiendo ese estado.";

	private bool HayFiltros =>
		!string.IsNullOrEmpty(Termino) || PosicionFiltrada != TODAS || EstadoFiltrado != ACTIVOS || HayAlertaAplicada;

	/// <summary>Vuelve al índice completo. El orden no es un filtro y se conserva.</summary>
	private void ExecuteQuitarFiltrosCommand()
	{
		Termino = string.Empty;
		PosicionFiltrada = TODAS;
		EstadoFiltrado = ACTIVOS;
		AlertaAplicada = null;
	}

	private void Refiltrar()
	{
		DocentesFiltrados.Refresh();
		OnPropertyChanged(nameof(Resumen));
		OnPropertyChanged(nameof(MensajeListaVacia));
		QuitarFiltrosCommand.NotifyCanExecuteChanged();
	}

	partial void OnTerminoChanged(string value) =>
		Refiltrar();

	partial void OnPosicionFiltradaChanged(string value) =>
		Refiltrar();

	partial void OnEstadoFiltradoChanged(string value)
	{
		if (VeDesafectados)
		{
			PosicionFiltrada = TODAS;
			AlertaAplicada = null;
		}

		// El elegido que sale del alcance no puede seguir siendo el sujeto de la ficha.
		if (LegajoDocenteSeleccionado is { } elegido && elegido.EstaActivo == VeDesafectados)
		{
			LegajoDocenteSeleccionado = null;
		}

		Refiltrar();
	}

	partial void OnCargandoChanged(bool value) =>
		OnPropertyChanged(nameof(Resumen));

	partial void OnAlertaAplicadaChanged(AlertaDocentesViewModel? value)
	{
		foreach (var alerta in Alertas)
		{
			alerta.EstaAplicada = ReferenceEquals(alerta, value);
		}

		if (value is not null && VeDesafectados)
		{
			EstadoFiltrado = ACTIVOS;
		}

		// El seleccionado que la alerta oculta no puede seguir siendo el sujeto de la ficha.
		if (value is not null && LegajoDocenteSeleccionado is not null && !value.Docentes.Contains(LegajoDocenteSeleccionado.DocenteID))
		{
			LegajoDocenteSeleccionado = null;
		}

		Refiltrar();
	}
	#endregion

	#region Orden
	partial void OnOrdenElegidoChanged(string value) => AplicarOrden();

	/// <summary>El apellido desempata: dos legajos iguales no saltan de lugar entre recargas.</summary>
	private void AplicarOrden()
	{
		var porLegajo = OrdenElegido is ORDEN_LEGAJO_ASCENDENTE or ORDEN_LEGAJO_DESCENDENTE;
		var sentido = OrdenElegido is ORDEN_APELLIDO_DESCENDENTE or ORDEN_LEGAJO_DESCENDENTE
			? ListSortDirection.Descending
			: ListSortDirection.Ascending;

		using (DocentesFiltrados.DeferRefresh())
		{
			DocentesFiltrados.SortDescriptions.Clear();
			DocentesFiltrados.SortDescriptions.Add(new SortDescription(
				porLegajo ? nameof(LegajoDocenteViewModel.Legajo) : nameof(LegajoDocenteViewModel.NombreCompleto), sentido));

			if (porLegajo)
			{
				DocentesFiltrados.SortDescriptions.Add(new SortDescription(nameof(LegajoDocenteViewModel.NombreCompleto), ListSortDirection.Ascending));
			}
		}
	}
	#endregion

	#region Alertas
	/// <summary>Elegir la alerta aplicada la quita: el chip funciona como interruptor.</summary>
	private void ExecuteAplicarAlertaCommand(AlertaDocentesViewModel? alerta) =>
		AlertaAplicada = alerta is null || ReferenceEquals(alerta, AlertaAplicada) ? null : alerta;

	/// <remarks>
	/// Sin diálogo de error, como el indicador de cátedras: el panel es secundario. Tras recargar,
	/// la alerta aplicada se busca por clave entre las nuevas; si se quedó sin docentes, el filtro
	/// se levanta en lugar de dejar el índice vacío.
	/// </remarks>
	private async Task CargarAlertasAsync()
	{
		string? claveAplicada = AlertaAplicada?.Clave;
		IReadOnlyList<AlertaDocentesViewModel> nuevas;

		try
		{
			nuevas = AlertaDocentesViewModel.Desde(await _servicioDocentes.ConsultarAlertasDocentesAsync());
		}
		catch (Exception)
		{
			nuevas = Array.Empty<AlertaDocentesViewModel>();
		}

		Alertas.Clear();
		foreach (var alerta in nuevas)
		{
			Alertas.Add(alerta);
		}

		OnPropertyChanged(nameof(HayAlertas));
		OnPropertyChanged(nameof(AlertasUrgentes));
		OnPropertyChanged(nameof(HayAlertasUrgentes));
		OnPropertyChanged(nameof(AlertasPrevistas));
		OnPropertyChanged(nameof(HayAlertasPrevistas));
		AlertaAplicada = nuevas.FirstOrDefault(x => x.Clave == claveAplicada);
	}
	#endregion

	#region CargarCommand
	/// <summary>
	/// Trae el listado completo de docentes activos al abrir la pantalla.
	/// </summary>
	/// <remarks>
	/// <c>IServicioDocente.ListarDocentesActivosAsync</c> ya existía y no la llamaba nadie: la
	/// pantalla obligaba a escribir un nombre y apretar "Buscar" antes de mostrar una sola
	/// fila. Eso convierte el índice en una adivinanza —hay que saber a quién se busca para
	/// poder ver quién hay— y es el motivo principal por el que la pantalla se sentía vacía.
	/// </remarks>
	private async Task ExecuteCargarCommandAsync()
	{
		Cargando = true;

		try
		{
			var response = await _servicioDocentes.ListarDocentesAsync();

			LegajosDocentes.Clear();
			foreach (var legajoDocente in response)
			{
				LegajosDocentes.Add(new LegajoDocenteViewModel(legajoDocente));
			}

			DocentesFiltrados.Refresh();
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo cargar el listado de docentes");
		}
		finally
		{
			Cargando = false;
			OnPropertyChanged(nameof(Resumen));
			OnPropertyChanged(nameof(MensajeListaVacia));
		}

		await CargarCatedrasSinDocenteAsync();
		await CargarAlertasAsync();
	}

	/// <remarks>
	/// Aparte del listado y sin diálogo de error: el indicador es secundario, y si el conteo falla el
	/// índice tiene que seguir siendo usable. Queda oculto, que es lo mismo que "no hay ninguna".
	/// </remarks>
	private async Task CargarCatedrasSinDocenteAsync()
	{
		try
		{
			CatedrasSinDocente = await _servicioCatedra.ContarCatedrasSinDocenteEnFuncionesAsync();
		}
		catch (Exception)
		{
			CatedrasSinDocente = 0;
		}

		VerCatedrasSinDocenteCommand.NotifyCanExecuteChanged();
	}
	#endregion

	#region DesafectarCommand
	/// <remarks>
	/// La baja blanda: cierra el período del legajo y lo marca inactivo, sin borrar nada. Se separa del
	/// borrado real con dos botones de verbos distintos: un soft delete llamado "Quitar" parecería
	/// un borrado.
	/// </remarks>
	private bool CanExecuteDesafectarCommand() =>
		LegajoDocenteSeleccionado is { EstaActivo: true };

	/// <remarks>
	/// Pregunta primero a Core qué cerraría la baja. Si la va a rechazar, no se ofrece una
	/// confirmación condenada a fallar: se explica qué hay que resolver antes, como en Eliminar.
	/// </remarks>
	private async Task ExecuteDesafectarCommandAsync()
	{
		if (LegajoDocenteSeleccionado is null)
		{
			return;
		}

		string nombre = LegajoDocenteSeleccionado.NombreCompleto;
		string legajo = LegajoDocenteSeleccionado.Legajo;
		var request = new DocenteIDRequest(LegajoDocenteSeleccionado.DocenteID);

		ImpactoDesafectacionDocenteResponse impacto;
		try
		{
			impacto = await _servicioDocentes.ConsultarImpactoDesafectacionDocenteAsync(request);
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo averiguar qué cerraría la baja");
			return;
		}

		if (impacto.EstaBloqueado)
		{
			_dialogService.MostrarAdvertencia(DescribirBloqueoDeDesafectacion(impacto, nombre), "No se puede desafectar");
			return;
		}

		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Destructiva(
				titulo: $"Desafectar a {nombre} del personal docente",
				consecuencia: DescribirConsecuenciaDeDesafectacion(impacto, legajo),
				verbo: "Desafectar")))
		{
			return;
		}

		try
		{
			await _servicioDocentes.DesafectarDocenteAsync(request);
			LegajoDocenteSeleccionado = null;

			await ExecuteCargarCommandAsync();

			_dialogService.MostrarInformacion($"{nombre} quedó desafectado.", "Docente desafectado");
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo desafectar el docente");
		}
	}

	/// <summary>Por qué <c>Core</c> va a rechazar la baja, y qué resolver antes. Un motivo por renglón.</summary>
	internal static string DescribirBloqueoDeDesafectacion(ImpactoDesafectacionDocenteResponse impacto, string nombre)
	{
		var motivos = new List<string>();

		if (impacto.DesignacionesVigentes > 0)
		{
			motivos.Add($"Tiene {Contar(impacto.DesignacionesVigentes, "designación vigente", "designaciones vigentes")} en cátedras: "
					  + "hay que finalizarlas o reemplazarlas, porque la cátedra quedaría sin ocupante.");
		}

		if (impacto.DivisionesACargo > 0)
		{
			motivos.Add($"Es preceptor de {Contar(impacto.DivisionesACargo, "división", "divisiones")}: "
					  + "hay que asignarles otro preceptor antes.");
		}

		if (impacto.EsElUltimoAdministrador)
		{
			motivos.Add("Tiene la única cuenta con rol Administrador, y un docente desafectado no ingresa al sistema: "
					  + "hay que darle ese rol a otra cuenta antes.");
		}

		return $"{nombre} no se puede desafectar todavía.\n\n• {string.Join("\n• ", motivos)}";
	}

	/// <summary>Qué cierra la baja, con las cifras exactas.</summary>
	internal static string DescribirConsecuenciaDeDesafectacion(ImpactoDesafectacionDocenteResponse impacto, string legajo)
	{
		string cierre = $"El legajo {legajo} se cierra con la fecha de hoy y queda inactivo.";

		var partes = new List<string>();

		if (impacto.PuestosActivos > 0)
		{
			partes.Add($"{Verbo(impacto.PuestosActivos, "se rescinde", "se rescinden")} {Contar(impacto.PuestosActivos, "puesto activo", "puestos activos")}");
		}

		if (impacto.PuestosPendientes > 0)
		{
			partes.Add($"{Verbo(impacto.PuestosPendientes, "se elimina", "se eliminan")} {Contar(impacto.PuestosPendientes, "puesto pendiente", "puestos pendientes")}");
		}

		if (impacto.LicenciasPendientes > 0)
		{
			partes.Add($"{Verbo(impacto.LicenciasPendientes, "se rechaza", "se rechazan")} {Contar(impacto.LicenciasPendientes, "licencia pendiente", "licencias pendientes")}");
		}

		if (impacto.LicenciasEnCurso > 0)
		{
			partes.Add($"{Verbo(impacto.LicenciasEnCurso, "se finaliza", "se finalizan")} {Contar(impacto.LicenciasEnCurso, "licencia en curso", "licencias en curso")}, con hoy como reintegro");
		}

		string efectos = partes.Count switch
		{
			0 => string.Empty,
			1 => $" Además, {partes[0]}.",
			_ => $" Además, {string.Join(", ", partes.Take(partes.Count - 1))} y {partes.Last()}."
		};

		return $"{cierre}{efectos} No se borra nada: el legajo sigue consultable y se puede reactivar. "
			 + "Para borrarlo del sistema está la acción Eliminar.";
	}

	private static string Contar(int cantidad, string singular, string plural) =>
		cantidad is 1 ? $"1 {singular}" : $"{cantidad} {plural}";

	private static string Verbo(int cantidad, string singular, string plural) =>
		cantidad is 1 ? singular : plural;
	#endregion

	#region ReactivarCommand
	private bool CanExecuteReactivarCommand() =>
		LegajoDocenteSeleccionado is { EstaActivo: false };

	/// <remarks>
	/// Se confirma porque cambia el legajo a la vista de todos, aunque no destruye nada. Los
	/// cargos no vuelven solos, y el diálogo lo dice para que nadie espere encontrarlos.
	/// </remarks>
	private async Task ExecuteReactivarCommandAsync()
	{
		if (LegajoDocenteSeleccionado is null)
		{
			return;
		}

		string nombre = LegajoDocenteSeleccionado.NombreCompleto;

		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
				titulo: $"Reactivar a {nombre}",
				mensaje: $"El legajo {LegajoDocenteSeleccionado.Legajo} vuelve a estar abierto, con su alta original y sin fecha de baja. "
					   + "Sus puestos anteriores no se reactivan: hay que cargarle los que ejerza ahora desde Puestos.",
				verbo: "Reactivar")))
		{
			return;
		}

		try
		{
			await _servicioDocentes.ReactivarDocenteAsync(new DocenteIDRequest(LegajoDocenteSeleccionado.DocenteID));
			LegajoDocenteSeleccionado = null;

			await ExecuteCargarCommandAsync();

			_dialogService.MostrarInformacion($"{nombre} volvió al personal docente.", "Docente reactivado");
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo reactivar el docente");
		}
	}
	#endregion

	#region EliminarCommand
	private bool CanExecuteEliminarCommand() =>
		LegajoDocenteSeleccionado is not null;

	/// <remarks>
	/// El borrado físico. El texto anterior de este diálogo afirmaba dos cosas falsas: que "las
	/// cátedras donde esté designado quedan sin docente en funciones" —no pasaba nada, el caso de uso
	/// sólo desafectaba— y que "sus licencias y puestos ya registrados se conservan", que era cierto
	/// justamente porque no borraba. Ahora borra, y las cifras salen del caso de uso.
	/// </remarks>
	private async Task ExecuteEliminarCommandAsync()
	{
		if (LegajoDocenteSeleccionado is null)
		{
			return;
		}

		string nombre = LegajoDocenteSeleccionado.NombreCompleto;
		string legajo = LegajoDocenteSeleccionado.Legajo;
		var request = new DocenteIDRequest(LegajoDocenteSeleccionado.DocenteID);

		ImpactoEliminacionDocenteResponse impacto;
		try
		{
			impacto = await _servicioDocentes.ConsultarImpactoEliminacionDocenteAsync(request);
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo averiguar qué se perdería");
			return;
		}

		// Si Core va a rechazar, no se pregunta: se dice qué hay que desarmar antes. Pedirle al
		// usuario que confirme algo que no va a pasar es el defecto de forma que el curso también
		// evita con su guarda de divisiones.
		if (impacto.EstaBloqueado)
		{
			_dialogService.MostrarAdvertencia(DescribirBloqueo(impacto, nombre), "No se puede eliminar");
			return;
		}

		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Destructiva(
				titulo: $"Eliminar el legajo de {nombre}",
				consecuencia: DescribirConsecuenciaDelDocente(impacto, legajo),
				verbo: "Eliminar docente")))
		{
			return;
		}

		try
		{
			await _servicioDocentes.EliminarDocenteAsync(request);
			LegajoDocenteSeleccionado = null;

			// Recargar: dejar la fila borrada en pantalla es la forma más rápida de que
			// alguien vuelva a operar sobre un registro que ya no existe.
			await ExecuteCargarCommandAsync();

			_dialogService.MostrarInformacion($"{nombre} ya no figura en el sistema.", "Docente eliminado");
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo eliminar el docente");
		}
	}

	/// <summary>Por qué <c>Core</c> va a rechazar el borrado, y qué hacer antes.</summary>
	internal static string DescribirBloqueo(ImpactoEliminacionDocenteResponse impacto, string nombre)
	{
		if (impacto.EsElUltimoAdministrador)
		{
			return $"{nombre} tiene la única cuenta con rol Administrador. Si se elimina, nadie "
				 + "puede crear usuarios ni asignar roles, y el sistema queda sin forma de "
				 + "recuperar su administración desde la aplicación. Hay que darle el rol "
				 + "Administrador a otra cuenta antes.";
		}

		string designaciones = impacto.DesignacionesVigentes is 1
			? "1 designación vigente"
			: $"{impacto.DesignacionesVigentes} designaciones vigentes";

		return $"{nombre} tiene {designaciones} en cátedras. Hay que finalizarlas o "
			 + "reemplazarlas antes de eliminar el legajo: la cátedra pertenece a la materia y no "
			 + "al docente, así que el borrado no puede dejarla sin ocupante por su cuenta. "
			 + "Si lo que buscás es darlo de baja conservando el legajo, usá Desafectar.";
	}

	/// <summary>
	/// El texto de la consecuencia, con las cifras exactas de lo que el borrado destruye.
	/// </summary>
	/// <remarks>
	/// Dice que las planillas de asistencia conservan la firma <strong>sin un número</strong>: es un
	/// hecho fijo de la operación y contarlo exigiría recorrer <c>planilla_asistencia</c> entera, que
	/// se quedó sin índice por <c>preceptor_id</c> al quitarse la clave ajena. Vale decirlo igual,
	/// porque es lo único del borrado que deja un identificador apuntando a alguien que ya no está.
	/// </remarks>
	internal static string DescribirConsecuenciaDelDocente(ImpactoEliminacionDocenteResponse impacto, string legajo)
	{
		string planillas = "Las planillas de asistencia que haya firmado se conservan, con su firma.";

		if (!impacto.TieneVinculos)
		{
			return $"El legajo {legajo} se borra del sistema, junto con sus puestos. "
				 + $"{planillas} Esta acción no se puede deshacer.";
		}

		var partes = new List<string>();

		if (impacto.Licencias > 0)
		{
			partes.Add(impacto.Licencias is 1 ? "1 licencia" : $"{impacto.Licencias} licencias");
		}

		if (impacto.DesignacionesCerradas > 0)
		{
			partes.Add(impacto.DesignacionesCerradas is 1
				? "1 designación ya finalizada"
				: $"{impacto.DesignacionesCerradas} designaciones ya finalizadas");
		}

		if (impacto.TieneUsuario)
		{
			partes.Add("su usuario del sistema, con los roles que tenga");
		}

		string lista = partes.Count switch
		{
			0 => string.Empty,
			1 => partes[0],
			_ => $"{string.Join(", ", partes.Take(partes.Count - 1))} y {partes.Last()}"
		};

		string borrado = partes.Count > 0
			? $"Se borran {lista}, además del legajo {legajo} y sus puestos."
			: $"Se borra el legajo {legajo} y sus puestos.";

		string preceptor = impacto.DivisionesQueQuedanSinPreceptor > 0
			? " " + (impacto.DivisionesQueQuedanSinPreceptor is 1
					? "1 división queda sin preceptor"
					: $"{impacto.DivisionesQueQuedanSinPreceptor} divisiones quedan sin preceptor")
				  + " y hay que asignarle otro para poder abrir su planilla del día."
			: string.Empty;

		return $"{borrado}{preceptor} {planillas} Esta acción no se puede deshacer.";
	}
	#endregion

	#region NavigationCommand
	private bool CanExecuteNavigationCommand(object? obj) =>
		LegajoDocenteSeleccionado is not null;

	private void ExecuteNavigationCommand(object? obj)
	{
		if (LegajoDocenteSeleccionado is null)
		{
			return;
		}

		_perfilBuscadoStore.PersonaID = LegajoDocenteSeleccionado.DocenteID;
		_perfilBuscadoStore.Documento = LegajoDocenteSeleccionado.DocumentoNacionalIdentidad;

		switch (obj)
		{
			case "Licencia":
				_gestionLicenciasNavigationService.Navigate();
				break;
			case "Perfil":
				// El perfil lee al docente de LegajoStore, escrito arriba. Acá se mandaba además un
				// DocenteSeleccionadoMessage que nadie recibía: el perfil nace después del Send y el
				// mensajero no tiene replay, que es justamente el caso del store.
				_perfilDocenteNavigationService.Navigate();
				break;
			case "Puesto":
				_gestionPuestosNavigationService.Navigate();
				break;
		}
	}
	#endregion
}
