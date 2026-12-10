using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioLicencias;
using Core.ServicioLicencias.DTOs.Requests;
using Core.Shared.Seguridad;
using Domain.Shared;
using Domain.Usuarios;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;

namespace WPF_Desktop.ViewModels.Licencias;

/// <summary>
/// Bandeja de licencias pendientes de todos los docentes, para quien las resuelve: Dirección y
/// Secretaría Académica deciden desde acá sin entrar al legajo de cada docente.
/// </summary>
/// <remarks>
/// <para>
/// Qué filas ve la sesión lo decide <c>Core</c> (<c>ListarLicenciasPendientesAsync</c> omite las
/// que no puede resolver); acá sólo se habilitan los botones con el mismo permiso por artículo que
/// exige el servicio. La seguridad sigue en <c>Core</c>.
/// </para>
/// <para>
/// La observación se edita en la bandeja y no en la fila: es lo que se guarda con la decisión
/// (el motivo del rechazo, quién autoriza). Arranca con la de la solicitud porque el servicio la
/// reemplaza, y mandarla vacía borraría lo que se cargó con la solicitud.
/// </para>
/// </remarks>
internal partial class LicenciasPendientesViewModel : ObservableObject
{
	private readonly IServicioLicencia _servicioLicencia;
	private readonly IDialogService _dialogService;
	private readonly ISesionActual _sesion;

	[ObservableProperty]
	private ObservableCollection<LicenciaPendienteViewModel> _pendientes = new();

	private readonly INavigationService _licenciasDelDocenteNavigationService;
	private readonly LegajoStore _legajoStore;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(AprobarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(RechazarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(VerDocenteCommand))]
	[NotifyPropertyChangedFor(nameof(HaySeleccion))]
	private LicenciaPendienteViewModel? _seleccionada;

	[ObservableProperty]
	private string? _observacion;

	/// <summary>No hay pendientes que la sesión pueda resolver: la bandeja muestra el aviso en lugar del listado.</summary>
	[ObservableProperty]
	private bool _bandejaVacia;

	public bool HaySeleccion => Seleccionada is not null;

	#region Commands
	public IAsyncRelayCommand CargarCommandAsync { get; }
	public IAsyncRelayCommand AprobarCommandAsync { get; }
	public IAsyncRelayCommand RechazarCommandAsync { get; }
	public IRelayCommand VerDocenteCommand { get; }
	#endregion

	/// <summary>Las cátedras que la última aprobación dejó sin docente en funciones (UI-81).</summary>
	public CatedrasSinCubrirViewModel CatedrasSinCubrir { get; }


	public LicenciasPendientesViewModel(IServicioLicencia servicioLicencia,
										IDialogService dialogService,
										ISesionActual sesion,
										INavigationService<GestionLicenciasViewModel> licenciasDelDocenteNavigationService,
										LegajoStore legajoStore,
										CatedrasSinCubrirViewModel catedrasSinCubrir)
	{
		_servicioLicencia = servicioLicencia;
		_dialogService = dialogService;
		_sesion = sesion;
		_licenciasDelDocenteNavigationService = licenciasDelDocenteNavigationService;
		_legajoStore = legajoStore;
		CatedrasSinCubrir = catedrasSinCubrir;

		CargarCommandAsync = new AsyncRelayCommand(ExecuteCargarCommandAsync);
		AprobarCommandAsync = new AsyncRelayCommand(ExecuteAprobarCommandAsync, PuedeResolver);
		RechazarCommandAsync = new AsyncRelayCommand(ExecuteRechazarCommandAsync, PuedeResolver);
		VerDocenteCommand = new RelayCommand(ExecuteVerDocenteCommand, () => Seleccionada is not null);
	}

	/// <summary>
	/// Abre las licencias del docente de la fila: el historial que hace falta para decidir (si ya
	/// tuvo otras en el año, si se superponen) sin volver al menú y buscarlo.
	/// </summary>
	/// <remarks>
	/// Es una consulta: no lleva guarda. Adentro, cargar y editar exigen <c>GestionarDocentes</c> y
	/// resolver, el permiso del artículo, igual que si se llegara desde Docentes.
	/// </remarks>
	private void ExecuteVerDocenteCommand()
	{
		_legajoStore.PersonaID = Seleccionada!.DocenteID; // CanExecute ya descartó el null
		_licenciasDelDocenteNavigationService.Navigate();
	}

	/// <summary>
	/// El permiso cambia con el artículo de la fila elegida, así que no se puede envolver el
	/// CanExecute en un <c>Permite</c> de permiso fijo: es el mismo criterio que
	/// <c>ServicioLicencia.PermisoParaResolver</c>.
	/// </summary>
	private bool PuedeResolver() =>
		Seleccionada is not null
		&& _sesion.TienePermiso(Seleccionada.ResolucionAcademica ? Permiso.ResolverLicenciasAcademicas : Permiso.ResolverLicencias);

	partial void OnSeleccionadaChanged(LicenciaPendienteViewModel? value) =>
		Observacion = value?.Observacion;

	public async Task ExecuteCargarCommandAsync()
	{
		try
		{
			var pendientes = await _servicioLicencia.ListarLicenciasPendientesAsync();

			Pendientes = new ObservableCollection<LicenciaPendienteViewModel>(pendientes.Select(x => new LicenciaPendienteViewModel(x)));
			Seleccionada = null;
			BandejaVacia = Pendientes.Count == 0;
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudieron cargar las licencias pendientes");
		}
	}

	private async Task ExecuteAprobarCommandAsync()
	{
		var licencia = Seleccionada!;

		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
				titulo: $"Aprobar la licencia de {licencia.Docente}",
				mensaje: $"{licencia.Denominacion}: {DescribirPeriodo(licencia)}. "
					   + "La licencia deja de estar pendiente y el docente deja de estar en funciones en sus cátedras.",
				verbo: "Aprobar licencia")))
		{
			return;
		}

		try
		{
			await _servicioLicencia.AprobarLicencia(new ActualizarEstadoLicenciaRequest(licencia.LicenciaID, licencia.DocenteID, Observacion));
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo aprobar la licencia");
			return;
		}

		// La licencia ya quedó aprobada: si la consulta del impacto falla, se avisa aparte y no
		// como si la aprobación hubiera fallado.
		string impacto;
		try
		{
			impacto = CatedrasSinCubrirViewModel.DescribirImpacto(await CatedrasSinCubrir.CargarAsync(licencia.DocenteID, licencia.Docente));
		}
		catch (Exception)
		{
			CatedrasSinCubrir.Ocultar();
			impacto = " No se pudo consultar qué cátedras quedaron sin docente en funciones: revisalo en Docentes.";
		}

		_dialogService.MostrarInformacion($"{licencia.Docente}: {licencia.Denominacion}." + impacto, "Licencia aprobada");
		await ExecuteCargarCommandAsync();
	}

	private async Task ExecuteRechazarCommandAsync()
	{
		var licencia = Seleccionada!;

		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
				titulo: $"Rechazar la licencia de {licencia.Docente}",
				mensaje: $"{licencia.Denominacion}: {DescribirPeriodo(licencia)}. "
					   + "La solicitud queda rechazada y no se puede aprobar después. La observación queda como motivo.",
				verbo: "Rechazar licencia")))
		{
			return;
		}

		await DecidirAsync(licencia,
			() => _servicioLicencia.RechazarLicencia(new ActualizarEstadoLicenciaRequest(licencia.LicenciaID, licencia.DocenteID, Observacion)),
			"Licencia rechazada", "No se pudo rechazar la licencia");
	}

	private async Task DecidirAsync(LicenciaPendienteViewModel licencia, Func<Task> decision, string tituloExito, string tituloError)
	{
		try
		{
			await decision();

			_dialogService.MostrarInformacion($"{licencia.Docente}: {licencia.Denominacion}.", tituloExito);
			await ExecuteCargarCommandAsync();
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, tituloError);
		}
	}

	private static string DescribirPeriodo(LicenciaPendienteViewModel licencia) =>
		licencia.FechaFin.HasValue
			? $"{licencia.Dias} días, del {licencia.FechaInicio.EnFormatoCorto()} al {licencia.FechaFin.Value.EnFormatoCorto()}"
			: $"indefinida desde el {licencia.FechaInicio.EnFormatoCorto()}";
}
