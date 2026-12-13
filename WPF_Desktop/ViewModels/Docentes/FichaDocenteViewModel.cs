using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.Shared.Seguridad;
using Domain.Usuarios;
using System;
using System.Threading.Tasks;
using WPF_Desktop.Navigation;
using WPF_Desktop.Security;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Docentes.Catedras;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using WPF_Desktop.ViewModels.Docentes.Puestos;

namespace WPF_Desktop.ViewModels.Docentes;

/// <summary>
/// Cabecera común de Perfil, Puestos y Licencias: a quién pertenece la pantalla (nombre y legajo) y
/// el salto entre las tres sin volver al índice. Desde acá también se designa al docente en una
/// cátedra.
/// </summary>
/// <remarks>
/// ViewModel hijo: lo resuelve cada pantalla en su propio scope y le dice cuál es su
/// <see cref="Seccion"/>. El docente sale de <see cref="LegajoStore"/>, el mismo que leen las tres.
/// </remarks>
internal partial class FichaDocenteViewModel : ObservableObject
{
	public const string PERFIL = "Perfil";
	public const string PUESTOS = "Puestos";
	public const string LICENCIAS = "Licencias";

	private readonly IServicioDocente _servicioDocente;
	private readonly IDialogService _dialogService;
	private readonly LegajoStore _legajoStore;
	private readonly DesignacionStore _designacionStore;
	private readonly INavigationService _perfilNavigationService;
	private readonly INavigationService _puestosNavigationService;
	private readonly INavigationService _licenciasNavigationService;
	private readonly INavigationService _catedrasSinDocenteNavigationService;

	[ObservableProperty]
	private string _nombreCompleto = string.Empty;

	[ObservableProperty]
	private string _legajo = string.Empty;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(DesignarCommand))]
	private bool _activo;

	/// <summary>La pantalla que monta la ficha: su pestaña queda marcada y no navega.</summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(IrACommand))]
	private string _seccion = string.Empty;

	public IAsyncRelayCommand CargarCommandAsync { get; }
	public IRelayCommand<string> IrACommand { get; }
	public IRelayCommand DesignarCommand { get; }


	public FichaDocenteViewModel(IServicioDocente servicioDocente,
								 IDialogService dialogService,
								 LegajoStore legajoStore,
								 DesignacionStore designacionStore,
								 ISesionActual sesion,
								 INavigationService<PerfilDocenteViewModel> perfilNavigationService,
								 INavigationService<GestionPuestosViewModel> puestosNavigationService,
								 INavigationService<GestionLicenciasViewModel> licenciasNavigationService,
								 INavigationService<CatedrasSinDocenteViewModel> catedrasSinDocenteNavigationService)
	{
		_servicioDocente = servicioDocente;
		_dialogService = dialogService;
		_legajoStore = legajoStore;
		_designacionStore = designacionStore;
		_perfilNavigationService = perfilNavigationService;
		_puestosNavigationService = puestosNavigationService;
		_licenciasNavigationService = licenciasNavigationService;
		_catedrasSinDocenteNavigationService = catedrasSinDocenteNavigationService;

		CargarCommandAsync = new AsyncRelayCommand(ExecuteCargarCommandAsync);
		IrACommand = new RelayCommand<string>(ExecuteIrACommand, seccion => seccion is not null && seccion != Seccion);
		// La designación la exige Core en Situación de revista; acá sólo se evita ofrecerla a quien
		// no la puede hacer, y a un docente desafectado, que el dominio no deja designar.
		DesignarCommand = new RelayCommand(ExecuteDesignarCommand, sesion.Permite(Permiso.GestionarCatedras, () => Activo));
	}

	private async Task ExecuteCargarCommandAsync()
	{
		if (_legajoStore.PersonaID is not { } docenteID)
		{
			return;
		}

		try
		{
			var legajo = await _servicioDocente.MostrarLegajoDocenteAsync(new DocenteIDRequest(docenteID));

			NombreCompleto = legajo.NombreCompleto;
			Legajo = legajo.Legajo;
			Activo = legajo.Activo;
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo cargar el docente");
		}
	}

	private void ExecuteIrACommand(string? seccion)
	{
		switch (seccion)
		{
			case PERFIL:
				_perfilNavigationService.Navigate();
				break;

			case PUESTOS:
				_puestosNavigationService.Navigate();
				break;

			case LICENCIAS:
				_licenciasNavigationService.Navigate();
				break;
		}
	}

	/// <summary>
	/// Lleva a las cátedras sin docente en funciones con el docente ya elegido: la cátedra que se
	/// elija allá abre su alta de designación a su nombre.
	/// </summary>
	private void ExecuteDesignarCommand()
	{
		if (_legajoStore.PersonaID is not { } docenteID)
		{
			return;
		}

		_designacionStore.DocenteID = docenteID;
		_designacionStore.NombreCompleto = NombreCompleto;
		_catedrasSinDocenteNavigationService.Navigate();
	}
}
