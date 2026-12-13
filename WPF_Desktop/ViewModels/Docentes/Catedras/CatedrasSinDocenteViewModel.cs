using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioCatedras;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias.SituacionRevista;

namespace WPF_Desktop.ViewModels.Docentes.Catedras;

/// <summary>
/// Cátedras sin nadie frente al curso (CORE-40), con lo que falta para cubrir cada una y el salto a
/// sus designaciones.
/// </summary>
/// <remarks>
/// Es una consulta: no lleva guarda. Lo que se haga en Situación de revista sigue exigiendo
/// <c>GestionarCatedras</c> en cada comando de esa pantalla.
/// </remarks>
internal partial class CatedrasSinDocenteViewModel : ObservableObject, IUbicacion
{
	private readonly IServicioCatedra _servicioCatedra;
	private readonly IDialogService _dialogService;
	private readonly INavigationService _situacionRevistaNavigationService;
	private readonly CursoStore _cursoStore;
	private readonly MateriaStore _materiaStore;
	private readonly CatedraStore _catedraStore;
	private readonly DesignacionStore _designacionStore;

	// Docente que se viene a designar desde su ficha. Se copia y el store se vacía al entrar: si el
	// usuario se va por el menú, la próxima Situación de revista no lo arrastra. Se repone al abrir.
	private readonly (Guid DocenteID, string NombreCompleto)? _aDesignar;

	/// <summary>Nombre del docente que se está por designar; vacío si se entró a consultar.</summary>
	public string Designando =>
		_aDesignar?.NombreCompleto ?? string.Empty;

	[ObservableProperty]
	private ObservableCollection<CatedraSinDocenteViewModel> _catedras = new();

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(AbrirCommand))]
	private CatedraSinDocenteViewModel? _seleccionada;

	/// <summary>Todas las cátedras tienen a alguien en funciones: se muestra el aviso en lugar del listado.</summary>
	[ObservableProperty]
	private bool _sinPendientes;

	public IAsyncRelayCommand CargarCommandAsync { get; }
	public IRelayCommand AbrirCommand { get; }
	public IRelayCommand VolverCommand { get; }

	public IReadOnlyList<Migaja> Ruta { get; }


	public CatedrasSinDocenteViewModel(IServicioCatedra servicioCatedra,
									   IDialogService dialogService,
									   INavigationService<GestionDocentesViewModel> gestionDocentesNavigationService,
									   INavigationService<GestionSituacionRevistaViewModel> situacionRevistaNavigationService,
									   CursoStore cursoStore,
									   MateriaStore materiaStore,
									   CatedraStore catedraStore,
									   DesignacionStore designacionStore)
	{
		_designacionStore = designacionStore;
		if (designacionStore.DocenteID is { } docenteID)
		{
			_aDesignar = (docenteID, designacionStore.NombreCompleto);
			designacionStore.Limpiar();
		}

		_servicioCatedra = servicioCatedra;
		_dialogService = dialogService;
		_situacionRevistaNavigationService = situacionRevistaNavigationService;
		_cursoStore = cursoStore;
		_materiaStore = materiaStore;
		_catedraStore = catedraStore;

		CargarCommandAsync = new AsyncRelayCommand(ExecuteCargarCommandAsync);
		AbrirCommand = new RelayCommand(ExecuteAbrirCommand, () => Seleccionada is not null);
		VolverCommand = new RelayCommand(gestionDocentesNavigationService.Navigate);

		Ruta = new[]
		{
			Migaja.Hacia("DOCENTES", VolverCommand),
			Migaja.Actual("CÁTEDRAS SIN DOCENTE EN FUNCIONES")
		};
	}

	private async Task ExecuteCargarCommandAsync()
	{
		try
		{
			var catedras = await _servicioCatedra.ListarCatedrasSinDocenteEnFuncionesAsync();

			Catedras = new ObservableCollection<CatedraSinDocenteViewModel>(catedras.Select(x => new CatedraSinDocenteViewModel(x)));
			Seleccionada = null;
			SinPendientes = Catedras.Count == 0;
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudieron cargar las cátedras sin docente");
		}
	}

	private void ExecuteAbrirCommand()
	{
		Seleccionada!.Elegir(_cursoStore, _materiaStore, _catedraStore); // CanExecute ya descartó el null

		if (_aDesignar is { } docente)
		{
			_designacionStore.DocenteID = docente.DocenteID;
			_designacionStore.NombreCompleto = docente.NombreCompleto;
		}

		_situacionRevistaNavigationService.Navigate();
	}
}
