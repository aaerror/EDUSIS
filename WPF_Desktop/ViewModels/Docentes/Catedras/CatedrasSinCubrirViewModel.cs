using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Requests;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using WPF_Desktop.Navigation;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Cursos.Curriculas.Materias.SituacionRevista;

namespace WPF_Desktop.ViewModels.Docentes.Catedras;

/// <summary>
/// Panel con las cátedras que un docente dejó sin nadie frente al curso, y el salto a las
/// designaciones de cada una. Lo montan las dos pantallas que aprueban licencias.
/// </summary>
/// <remarks>
/// Aprobar una licencia releva al docente en el mismo guardado (<c>LicenciaActivadaEventHandler</c>)
/// sin que la pantalla lo dijera: quien aprobaba no se enteraba de qué cursos quedaban sin profesor
/// ni si había suplente para ponerlo en funciones. Es un ViewModel hijo y no código repetido en las
/// dos pantallas para que el salto (los tres stores que lee Situación de revista) viva en un lugar.
/// </remarks>
internal partial class CatedrasSinCubrirViewModel : ObservableObject
{
	private readonly IServicioCatedra _servicioCatedra;
	private readonly INavigationService _situacionRevistaNavigationService;
	private readonly CursoStore _cursoStore;
	private readonly MateriaStore _materiaStore;
	private readonly CatedraStore _catedraStore;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HayCatedras))]
	private ObservableCollection<CatedraSinDocenteViewModel> _catedras = new();

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(AbrirCommand))]
	private CatedraSinDocenteViewModel? _seleccionada;

	[ObservableProperty]
	private string _titulo = string.Empty;

	public bool HayCatedras => Catedras.Count > 0;

	public IRelayCommand AbrirCommand { get; }
	public IRelayCommand OcultarCommand { get; }


	public CatedrasSinCubrirViewModel(IServicioCatedra servicioCatedra,
									  INavigationService<GestionSituacionRevistaViewModel> situacionRevistaNavigationService,
									  CursoStore cursoStore,
									  MateriaStore materiaStore,
									  CatedraStore catedraStore)
	{
		_servicioCatedra = servicioCatedra;
		_situacionRevistaNavigationService = situacionRevistaNavigationService;
		_cursoStore = cursoStore;
		_materiaStore = materiaStore;
		_catedraStore = catedraStore;

		AbrirCommand = new RelayCommand(ExecuteAbrirCommand, () => Seleccionada is not null);
		OcultarCommand = new RelayCommand(Ocultar);
	}

	/// <summary>
	/// Carga las cátedras que el docente dejó sin cubrir y devuelve cuántas son, para que la pantalla
	/// lo diga en el aviso de la aprobación.
	/// </summary>
	/// <remarks>
	/// Lanza si la consulta falla: la pantalla decide cómo avisarlo, porque la licencia ya quedó
	/// aprobada y el error no puede leerse como si la aprobación hubiera fallado.
	/// </remarks>
	public async Task<int> CargarAsync(Guid docenteID, string? docente = null)
	{
		var catedras = await _servicioCatedra.ListarCatedrasSinDocenteSegunDocenteAsync(new ListarCatedrasSegunDocenteRequest(docenteID));

		Titulo = string.IsNullOrWhiteSpace(docente)
			? "CÁTEDRAS QUE QUEDARON SIN DOCENTE EN FUNCIONES"
			: $"CÁTEDRAS QUE { docente.ToUpper() } DEJÓ SIN DOCENTE EN FUNCIONES";
		Catedras = new ObservableCollection<CatedraSinDocenteViewModel>(catedras.Select(x => new CatedraSinDocenteViewModel(x)));
		Seleccionada = null;

		return Catedras.Count;
	}

	public void Ocultar()
	{
		Catedras = new ObservableCollection<CatedraSinDocenteViewModel>();
		Seleccionada = null;
	}

	/// <summary>El texto que se suma al aviso de la aprobación según cuántas cátedras quedaron sin cubrir.</summary>
	public static string DescribirImpacto(int cantidad) =>
		cantidad switch
		{
			0 => string.Empty,
			1 => " Quedó 1 cátedra sin docente en funciones: está listada debajo.",
			_ => $" Quedaron { cantidad } cátedras sin docente en funciones: están listadas debajo."
		};

	private void ExecuteAbrirCommand()
	{
		Seleccionada!.Elegir(_cursoStore, _materiaStore, _catedraStore); // CanExecute ya descartó el null
		_situacionRevistaNavigationService.Navigate();
	}
}
