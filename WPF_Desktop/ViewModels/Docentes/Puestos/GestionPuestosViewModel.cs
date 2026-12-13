using Domain.Shared;
using WPF_Desktop.Security;
using Domain.Usuarios;
using Core.Shared.Seguridad;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.ServicioDocentes;
using Core.Shared.Catalogos;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Docentes;

namespace WPF_Desktop.ViewModels.Docentes.Puestos;

internal partial class GestionPuestosViewModel : ObservableObject, IUbicacion
{
	private readonly ISesionActual _sesion;

	#region Servicios
	private readonly IServicioDocente _servicioDocentes;
	private readonly IDialogService _dialogService;
	#endregion

	/// <summary>
	/// Docente cuyos puestos se gestionan, fijado una sola vez al construir.
	/// </summary>
	/// <remarks>
	/// <c>LegajoStore.PersonaID</c> es <c>Guid?</c> y la guarda va acá. Llegar a esta
	/// pantalla sin docente elegido es un defecto de navegación y no un estado de la pantalla:
	/// <c>GestionDocentesViewModel</c> escribe el store antes de navegar.
	/// </remarks>
	private readonly Guid _docenteID;


	[ObservableProperty]
	private string _mensaje = string.Empty;

	[ObservableProperty]
	private bool _habilitarMensaje;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	private bool _habilitarRegistro;

	/// <summary>
	/// El listado admite elegir y operar. Mientras el formulario está abierto queda a la vista pero
	/// deshabilitado: cambiar de fila cambiaría el puesto que se está editando.
	/// </summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(EditarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(EliminarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(RevocarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(ActivarCommandAsync))]
	private bool _habilitarListadoPuestos;

	/// <summary>El docente tiene algún puesto: decide si el listado se muestra.</summary>
	[ObservableProperty]
	private bool _hayPuestos;

	[ObservableProperty]
	private string _legajo = string.Empty;
	[ObservableProperty]
	private string _documento = string.Empty;
	[ObservableProperty]
	private string _nombreCompleto = string.Empty;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(EditarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(EliminarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(RevocarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(ActivarCommandAsync))]
	private PuestoDocenteViewModel _puestoDocente;

	#region Response
	private LegajoDocenteResponse _legajoDocenteResponse;
	#endregion

	[ObservableProperty]
	private ListCollectionView _puestosDocente;

	#region Commands
	public IAsyncRelayCommand ActivarCommandAsync { get; }
	public IAsyncRelayCommand CargarPuestosCommandAsync { get; }
	public IAsyncRelayCommand CancelarCommandAsync { get; }
	public IRelayCommand EditarCommandAsync { get; }
	public IAsyncRelayCommand EliminarCommandAsync { get; }
	public IAsyncRelayCommand RevocarCommandAsync { get; }
	public IAsyncRelayCommand GuardarCommandAsync { get; }

	public IRelayCommand RegistrarCommand { get; }
	public IRelayCommand VolverCommand { get; }
	#endregion

	public IReadOnlyList<Migaja> Ruta { get; }


	public GestionPuestosViewModel(IServicioDocente servicioDocentes,
								   IDialogService dialogService,
								   INavigationService<GestionDocentesViewModel> gestionDocentesNavigationService,
								   LegajoStore perfilBuscadoStore, ISesionActual sesion,
								   FichaDocenteViewModel ficha)
	{
		Ficha = ficha;
		Ficha.Seccion = FichaDocenteViewModel.PUESTOS;

		_sesion = sesion;
		_servicioDocentes = servicioDocentes;
		_dialogService = dialogService;
		_docenteID = perfilBuscadoStore.PersonaID
			?? throw new ArgumentNullException(nameof(perfilBuscadoStore), "Error al gestionar los puestos. Primero debe buscar un docente antes de continuar.");

		VolverCommand = new RelayCommand(gestionDocentesNavigationService.Navigate);

		Ruta = new[]
		{
			Migaja.Hacia("DOCENTES", VolverCommand),
			Migaja.Actual("PUESTOS")
		};

		ActivarCommandAsync = new AsyncRelayCommand(ExecuteActivarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteActivarCommand));
		CargarPuestosCommandAsync = new AsyncRelayCommand(ExecuteCargarPantallaAsync);
		CancelarCommandAsync = new AsyncRelayCommand(ExecuteCancelarCommandAsync, () => HabilitarRegistro);
		EditarCommandAsync = new RelayCommand(ExecuteEditarCommand, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteEditarCommand));
		EliminarCommandAsync = new AsyncRelayCommand(ExecuteEliminarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, () => SeleccionadoEn(EstadosDePuesto.Pendiente)));
		RevocarCommandAsync = new AsyncRelayCommand(ExecuteRevocarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, () => SeleccionadoEn(EstadosDePuesto.Activo)));
		GuardarCommandAsync = new AsyncRelayCommand(ExecuteGuardarCommandAsync, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteGuardarCommand));

		RegistrarCommand = new RelayCommand(ExecuteRegistrarCommand, _sesion.Permite(Permiso.GestionarDocentes, CanExecuteRegistrarCommand));

		HabilitarListadoPuestos = false;
		HabilitarRegistro = false;
		HabilitarMensaje = false;
	}

	/// <summary>
	/// Trae el legajo del docente y sus puestos.
	/// </summary>
	/// <remarks>
	/// El try/catch no estaba: una caída de la consulta subía al manejador global, que apaga la
	/// aplicación. Lo que falló acá es una lectura, y lo que corresponde es decirlo y dejar la
	/// pantalla en pie.
	/// </remarks>
	/// <summary>Cabecera común con Perfil y Licencias: a quién pertenece la pantalla y el salto entre las tres.</summary>
	public FichaDocenteViewModel Ficha { get; }

	// La ficha sólo al abrir la pantalla, y antes que los puestos: comparte el DbContext. Las recargas
	// después de guardar van directo a los puestos.
	private async Task ExecuteCargarPantallaAsync()
	{
		await Ficha.CargarCommandAsync.ExecuteAsync(null);
		await ExecuteCargarPuestosDocentesAsync();
	}

	private async Task ExecuteCargarPuestosDocentesAsync()
	{
		try
		{
			var docenteID = new DocenteIDRequest(_docenteID);
			_legajoDocenteResponse = await _servicioDocentes.MostrarLegajoDocenteAsync(docenteID);
			NombreCompleto = _legajoDocenteResponse.NombreCompleto;
			Legajo = _legajoDocenteResponse.Legajo;
			Documento = _legajoDocenteResponse.DNI;


			var puestos = await _servicioDocentes.ListarPuestosDocentesAsync(docenteID);
			if (puestos.IsNullOrEmpty())
			{
				Mensaje = $"{NombreCompleto} todavía no tiene puestos registrados. Agregá el primero con «Agregar puesto».";
				HabilitarMensaje = true;
				HayPuestos = false;
				HabilitarListadoPuestos = false;
			}
			else
			{
				var puestosDocentes = new ObservableCollection<PuestoDocenteViewModel>(puestos.Select(x => new PuestoDocenteViewModel(x)));

				PuestosDocente = new ListCollectionView(puestosDocentes);
				PuestosDocente.GroupDescriptions.Add(new PropertyGroupDescription("Estado"));

				Mensaje = string.Empty;
				HabilitarMensaje = false;
				HayPuestos = true;
				HabilitarListadoPuestos = true;
			}
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudieron cargar los puestos");
		}
	}

	#region ActivarCommandAsync
	private bool CanExecuteActivarCommand() =>
		SeleccionadoEn(EstadosDePuesto.Pendiente);

	/// <summary>Hay un puesto elegido en el listado, con el listado operable, y está en ese estado.</summary>
	private bool SeleccionadoEn(string estado) =>
		HabilitarListadoPuestos && PuestoDocente is not null && PuestoDocente.Estado.Equals(estado);

	/// <summary>
	/// Toma de posesión: pasa el puesto pendiente a activo.
	/// </summary>
	/// <remarks>
	/// Se confirma porque no tiene vuelta atrás: un puesto activo ya no se edita ni se elimina,
	/// sólo se revoca. Que el período haya iniciado lo decide el dominio, no el botón.
	/// </remarks>
	private async Task ExecuteActivarCommandAsync()
	{
		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
				titulo: $"Activar el puesto {PuestoDocente.Posicion} de {NombreCompleto}",
				mensaje: "El docente toma posesión del puesto. A partir de ahora el puesto ya no se puede editar ni eliminar; sólo revocar.",
				verbo: "Activar puesto")))
		{
			return;
		}

		try
		{
			var request = new ActivarPuestoDocenteRequest(DocenteID: _legajoDocenteResponse.DocenteID,
														  PuestoID: PuestoDocente.PuestoID);
			await _servicioDocentes.ActivarPuestoDocenteAsync(request);

			_dialogService.MostrarInformacion($"{PuestoDocente.Posicion} de {NombreCompleto}.", "Puesto activado");
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo activar el puesto");
		}

		await ExecuteCargarPuestosDocentesAsync();
	}
	#endregion

	#region CancelarCommandAsync
	/// <summary>
	/// Cierra el formulario. Recarga porque el formulario edita la fila del listado en el lugar: sin
	/// recargar, lo escrito y descartado seguiría a la vista.
	/// </summary>
	private async Task ExecuteCancelarCommandAsync()
	{
		await ExecuteCargarPuestosDocentesAsync();
		HabilitarRegistro = false;
	}
	#endregion

	#region EditarCommandAsync
	private bool CanExecuteEditarCommand() =>
		SeleccionadoEn(EstadosDePuesto.Pendiente);

	/// <summary>
	/// Abre el puesto elegido en el formulario de abajo. No guarda nada por su cuenta.
	/// </summary>
	private void ExecuteEditarCommand()
	{
		HabilitarListadoPuestos = false;
		HabilitarRegistro = true;
	}
	#endregion

	#region EliminarCommandAsync y RevocarCommandAsync
	/*
		Las dos acciones destructivas de la pantalla, en dos comandos. Compartían uno con un
		CommandParameter de texto y un switch: un parámetro mal escrito en la vista dejaba el botón
		deshabilitado para siempre, sin error.

		No son sinónimos y el diálogo lo dice. Revocar cierra un puesto que está ACTIVO —queda en el
		legajo con su fecha de fin—, y eliminar borra un puesto PENDIENTE que nunca entró en
		vigencia. Antes las dos preguntaban "¿Está seguro que desea…?" con un ícono de información, y
		la de eliminar no nombraba ni el puesto.
	*/
	private async Task ExecuteRevocarCommandAsync()
	{
		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Destructiva(
				titulo: $"Revocar el puesto {PuestoDocente.Posicion} de {NombreCompleto}",
				consecuencia: "El puesto se cierra con fecha de hoy y deja de contar como activo. "
							+ "Queda registrado en el legajo con su período, así que la antigüedad ya cumplida no se pierde.",
				verbo: "Revocar puesto")))
		{
			return;
		}

		try
		{
			var request = new RevocarPuestoDocenteRequest(DocenteID: _legajoDocenteResponse.DocenteID,
														  PuestoID: PuestoDocente.PuestoID,
														  FechaFin: null);
			await _servicioDocentes.RevocarPuestoDocenteAsync(request);

			_dialogService.MostrarInformacion($"{PuestoDocente.Posicion} de {NombreCompleto}.", "Puesto revocado");
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo revocar el puesto");
		}

		await ExecuteCargarPuestosDocentesAsync();
	}

	private async Task ExecuteEliminarCommandAsync()
	{
		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Destructiva(
				titulo: $"Eliminar el puesto {PuestoDocente.Posicion} de {NombreCompleto}",
				consecuencia: "El puesto está pendiente, así que se borra del legajo sin dejar registro. "
							+ "Esta acción no se puede deshacer.",
				verbo: "Eliminar puesto")))
		{
			return;
		}

		try
		{
			var request = new EliminarPuestoDocenteRequest(DocenteID: _legajoDocenteResponse.DocenteID,
														   PuestoID: PuestoDocente.PuestoID);
			await _servicioDocentes.EliminarPuestoDocenteAsync(request);

			_dialogService.MostrarInformacion($"{PuestoDocente.Posicion} de {NombreCompleto}.", "Puesto eliminado");
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo eliminar el puesto");
		}

		await ExecuteCargarPuestosDocentesAsync();
	}
	#endregion

	#region GuardarCommandAsync
	private bool CanExecuteGuardarCommand() =>
		HabilitarRegistro && PuestoDocente is not null && !PuestoDocente.HasErrors;

	/// <summary>
	/// Guarda el puesto del formulario: lo crea si es nuevo, lo edita si ya existía.
	/// </summary>
	/// <remarks>
	/// Sin confirmación previa. El usuario completó el formulario y apretó "Guardar puesto";
	/// preguntarle "¿Está seguro?" encima no agrega información —no se pierde nada, el puesto
	/// se puede editar o eliminar después— y convertía un alta en tres clics.
	/// </remarks>
	private async Task ExecuteGuardarCommandAsync()
	{
		var puestoID = PuestoDocente.PuestoID;
		bool esNuevo = Guid.Empty.Equals(puestoID);

		try
		{
			if (esNuevo)
			{
				var request = new RegistrarPuestoDocenteRequest(DocenteID: _legajoDocenteResponse.DocenteID,
																Posicion: PuestoDocente.Posicion,
																Estado: PuestoDocente.Estado,
																FechaInicio: PuestoDocente.FechaInicio,
																FechaFin: PuestoDocente.FechaFin);
				await _servicioDocentes.AgregarPuestoDocenteAsync(request);

				_dialogService.MostrarInformacion($"{PuestoDocente.Posicion} para {NombreCompleto}, desde el {PuestoDocente.FechaInicio.EnFormatoCorto()}.", "Puesto agregado");
			}
			else
			{
				var request = new EditarPuestoDocenteRequest(DocenteID: _legajoDocenteResponse.DocenteID,
															 PuestoID: puestoID,
															 Posicion: PuestoDocente.Posicion,
															 FechaInicio: PuestoDocente.FechaInicio,
															 FechaFin: PuestoDocente.FechaFin);
				await _servicioDocentes.EditarPuestoDocenteAsync(request);

				_dialogService.MostrarInformacion($"{PuestoDocente.Posicion} de {NombreCompleto}.", "Puesto actualizado");
			}
		}
		catch (Exception ex)
		{
			// El formulario queda abierto con lo cargado: antes se recargaba la lista y se
			// cerraba también ante el rechazo, y el usuario perdía lo que había escrito.
			_dialogService.MostrarError(ex.Message, esNuevo ? "No se pudo agregar el puesto" : "No se pudo actualizar el puesto");
			return;
		}

		await ExecuteCargarPuestosDocentesAsync();
		HabilitarRegistro = false;
	}
	#endregion

	#region RegistrarCommand
	private bool CanExecuteRegistrarCommand() =>
		!HabilitarRegistro;

	private void ExecuteRegistrarCommand()
	{
		PuestoDocente = new PuestoDocenteViewModel();

		HabilitarRegistro = true;
		HabilitarMensaje = false;
		HabilitarListadoPuestos = false;
	}
	#endregion
}