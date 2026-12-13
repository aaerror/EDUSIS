using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Core.ServicioDocentes;
using Core.Shared.DTOs.Personas.Requests;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.Store.NavigationStore;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Shared.Messages;

namespace WPF_Desktop.ViewModels.Shared.Modal;

/// <summary>
/// Buscador de docentes del modal. Reemplaza las dos copias del mismo bloque que estaban escritas a
/// mano en <c>GestionDivisionesView</c> (para asignar preceptor) y en
/// <c>GestionSituacionRevistaView</c> (para designar en una cátedra).
/// </summary>
/// <remarks>
/// Se cierra solo: tiene el <c>ModalWindowNavigationStore</c> y lo vacía al elegir o al cancelar. No
/// hace falta un comando de cierre en <c>MainViewModel</c>, porque la ventana no decide cuándo
/// termina el contenido del modal; el contenido sí.
///
/// Un término vacío lista a todos los docentes activos en lugar de no hacer nada: así el único botón
/// sirve para buscar y para ver la nómina, que antes eran dos ("Buscar" y "Ver docentes").
///
/// No avisa por cuadro de mensaje cuántas coincidencias hubo. La grilla está a la vista y su estado
/// vacío lo dice; un cuadro que hay que cerrar para ver el resultado que ya está en pantalla es el
/// mismo ruido que se le sacó al aviso del ingreso. Los errores del servicio sí se avisan.
///
/// EL ENCABEZADO LO ESCRIBE QUIEN ABRE, no este ViewModel: ver <see cref="BuscarContexto"/>. El
/// buscador no sabe —ni tiene por qué— si lo abrieron para poner un preceptor al frente de una
/// división o para designar a alguien en una cátedra, pero el que elige sí necesita saberlo, y es el
/// único dato de la decisión que no está en la grilla.
/// </remarks>
internal partial class BuscarViewModel : ObservableObject
{
	private readonly IServicioDocente _servicioDocente;
	private readonly IDialogService _dialogService;
	private readonly ModalWindowNavigationStore _modalNavigationStore;
	private readonly IMessenger _messenger;

	#region Contexto
	/// <summary>Nombra el DESTINO de la búsqueda, no la herramienta.</summary>
	public string Titulo { get; }

	/// <summary>El estado del destino: qué cargo se está cubriendo y cómo está hoy.</summary>
	public string Detalle { get; }

	/// <summary>Etiqueta del botón primario. Dice qué pasa al apretarlo, no qué control es.</summary>
	public string Verbo { get; }
	#endregion

	[ObservableProperty]
	private string _termino = string.Empty;

	[ObservableProperty]
	private ObservableCollection<LegajoDocenteViewModel> _resultados = new();

	[NotifyCanExecuteChangedFor(nameof(ElegirCommand))]
	[ObservableProperty]
	private LegajoDocenteViewModel? _seleccionado;

	public IAsyncRelayCommand BuscarCommandAsync { get; }
	public IRelayCommand ElegirCommand { get; }
	public IRelayCommand CancelarCommand { get; }


	public BuscarViewModel(IServicioDocente servicioDocente,
						   IDialogService dialogService,
						   ModalWindowNavigationStore modalNavigationStore,
						   BuscarContextoStore contextoStore,
						   IMessenger messenger)
	{
		_servicioDocente = servicioDocente;
		_dialogService = dialogService;
		_modalNavigationStore = modalNavigationStore;
		_messenger = messenger;

		// Se toma una sola vez, en el constructor: el ViewModel nace con cada apertura del modal y
		// el contexto es el parámetro de esa navegación. Tomar() repone el genérico.
		var contexto = contextoStore.Tomar();

		Titulo = contexto.Titulo;
		Detalle = contexto.Detalle;
		Verbo = contexto.Verbo;

		BuscarCommandAsync = new AsyncRelayCommand(ExecuteBuscarCommandAsync);
		ElegirCommand = new RelayCommand(ExecuteElegirCommand, CanExecuteElegirCommand);
		CancelarCommand = new RelayCommand(ExecuteCancelarCommand);
	}

	#region BuscarCommandAsync
	private async Task ExecuteBuscarCommandAsync()
	{
		try
		{
			var termino = Termino?.Trim() ?? string.Empty;

			var response = termino.Length is 0
				? await _servicioDocente.ListarDocentesActivosAsync()
				: await _servicioDocente.BuscarDocenteSegunNombreCompletoAsync(new NombreCompletoRequest(termino));

			Seleccionado = null;
			Resultados = response is null
				? new ObservableCollection<LegajoDocenteViewModel>()
				: new ObservableCollection<LegajoDocenteViewModel>(response.Select(docente => new LegajoDocenteViewModel(docente)));
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "Error en la búsqueda");
		}
	}
	#endregion

	#region ElegirCommand
	private bool CanExecuteElegirCommand() =>
		Seleccionado is not null;

	/// <summary>
	/// CIERRA Y DESPUÉS AVISA, en ese orden.
	/// </summary>
	/// <remarks>
	/// Antes mandaba el mensaje y después cerraba, y ahora que el receptor puede terminar la
	/// transacción al recibirlo —asignar el preceptor pide confirmación— ese orden levantaba el
	/// cuadro de diálogo con el modal todavía en pantalla: un diálogo encima de un modal encima de
	/// la página, para una sola decisión.
	///
	/// El elegido se copia antes porque <see cref="Cerrar"/> vacía <see cref="Seleccionado"/>.
	/// </remarks>
	private void ExecuteElegirCommand()
	{
		if (Seleccionado is not { } elegido)
		{
			return;
		}

		Cerrar();
		_messenger.Send(new DocenteElegidoMessage(elegido.DocenteID, elegido.NombreCompleto));
	}
	#endregion

	#region CancelarCommand
	private void ExecuteCancelarCommand() =>
		Cerrar();
	#endregion

	/// <summary>Vacía el store del modal, que es lo que lo oculta.</summary>
	private void Cerrar()
	{
		Termino = string.Empty;
		Seleccionado = null;
		Resultados = new ObservableCollection<LegajoDocenteViewModel>();

		_modalNavigationStore.Cerrar();
	}
}
