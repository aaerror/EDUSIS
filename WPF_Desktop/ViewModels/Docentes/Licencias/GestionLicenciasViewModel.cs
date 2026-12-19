using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioLicencias.DTOs.Requests;
using Core.ServicioLicencias;
using Domain.Shared;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System;
using Core.Shared.Seguridad;
using Domain.Usuarios;
using WPF_Desktop.Navigation;
using WPF_Desktop.Security;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using Microsoft.IdentityModel.Tokens;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Docentes.Catedras;

namespace WPF_Desktop.ViewModels.Docentes.Licencias;

internal partial class GestionLicenciasViewModel : ObservableValidator, IUbicacion
{
	#region Servicios
	private readonly IServicioLicencia _servicioLicencia;
	private readonly IDialogService _dialogService;
	private readonly ISesionActual _sesion;
	#endregion

	/// <summary>
	/// Docente cuyas licencias se gestionan, fijado una sola vez al construir.
	/// </summary>
	/// <remarks>
	/// <c>LegajoStore.PersonaID</c> es <c>Guid?</c>, y la guarda va acá una vez en
	/// lugar de repetir un <c>.Value</c> en los seis sitios que arman requests. Llegar a esta
	/// pantalla sin docente elegido es un defecto de navegación y no un estado de la pantalla:
	/// <c>GestionDocentesViewModel</c> escribe el store antes de navegar.
	/// </remarks>
	private readonly Guid _docenteID;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(EditarCommand))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	private bool _habilitarEdicion;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(EditarCommand))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	private bool _habilitarDetalleLicencias;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(RegistrarCommand))]
	private bool _habilitarUpsert;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(RegistrarCommand))]
	private bool _habilitarRegistro;

	[ObservableProperty]
	private bool _habilitarMessage;

	[ObservableProperty]
	private string _message = string.Empty;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(EditarCommand))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	[NotifyCanExecuteChangedFor(nameof(RegistrarCommand))]
	private LicenciaViewModel? _licenciaSeleccionada;

	[ObservableProperty]
	private ObservableCollection<LicenciaViewModel> _licencias = new();

	/// <summary>Días que suma la prórroga de la licencia aprobada seleccionada.</summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	private int _diasDeProrroga = 1;

	/// <summary>Último día de licencia que se le fija a una aprobada indefinida.</summary>
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommandAsync))]
	private DateTime? _fechaDeFin;

	#region Commands
	public IAsyncRelayCommand CargarLicenciasCommandAsync { get; }
	public IAsyncRelayCommand CancelarCommandAsync { get; }
	public IAsyncRelayCommand GuardarCommandAsync { get; }
	public IRelayCommand EditarCommand { get; }
	public IRelayCommand RegistrarCommand { get; }
	public IRelayCommand VolverCommand { get; }
	#endregion

	public IReadOnlyList<Migaja> Ruta { get; }

	/// <summary>Las cátedras que la última aprobación dejó sin docente en funciones (UI-81).</summary>
	public CatedrasSinCubrirViewModel CatedrasSinCubrir { get; }


	public GestionLicenciasViewModel(IServicioLicencia servicioLicencia,
									 IDialogService dialogService,
									 INavigationService<GestionDocentesViewModel> gestionDocentesNavigationService,
									 LegajoStore perfilBuscadoStore,
									 ISesionActual sesion,
									 CatedrasSinCubrirViewModel catedrasSinCubrir,
									 FichaDocenteViewModel ficha)
	{
		Ficha = ficha;
		Ficha.Seccion = FichaDocenteViewModel.LICENCIAS;

		_servicioLicencia = servicioLicencia;
		_dialogService = dialogService;
		_sesion = sesion;
		CatedrasSinCubrir = catedrasSinCubrir;
		_docenteID = perfilBuscadoStore.PersonaID
			?? throw new ArgumentNullException(nameof(perfilBuscadoStore), "Error al gestionar las licencias. Primero debe buscar un docente antes de continuar.");

		VolverCommand = new RelayCommand(gestionDocentesNavigationService.Navigate);

		Ruta = new[]
		{
			Migaja.Hacia("DOCENTES", VolverCommand),
			Migaja.Actual("LICENCIAS")
		};

		CargarLicenciasCommandAsync = new AsyncRelayCommand(ExecuteCargarPantallaAsync);
		CancelarCommandAsync = new AsyncRelayCommand<string>(ExecuteCancelarCommand, CanExecuteCancelarCommand);
		GuardarCommandAsync = new AsyncRelayCommand<string>(ExecuteGuardarCommandAsync, CanExecuteGuardarCommand);
		// Cargar, editar y borrar la solicitud es GestionarDocentes; aprobarla o rechazarla, el
		// permiso de resolución que corresponde al artículo (ver PuedeResolver). Secretaría
		// Académica llega a esta pantalla sólo para resolver: sin esto vería habilitado un
		// "Registrar licencia" que Core le niega.
		EditarCommand = new RelayCommand<string>(ExecuteEditarCommand, _sesion.Permite<string>(Permiso.GestionarDocentes, CanExecuteEditarCommand));
		RegistrarCommand = new RelayCommand<string>(ExecuteRegistrarCommand, _sesion.Permite<string>(Permiso.GestionarDocentes, CanExecuteRegistrarCommand));

		HabilitarUpsert = false;
		HabilitarRegistro = false;
		HabilitarEdicion = false;
	}

	/// <summary>Cabecera común con Perfil y Puestos: a quién pertenece la pantalla y el salto entre las tres.</summary>
	public FichaDocenteViewModel Ficha { get; }

	// La ficha sólo al abrir la pantalla, y antes que las licencias: comparte el DbContext.
	private async Task ExecuteCargarPantallaAsync()
	{
		await Ficha.CargarCommandAsync.ExecuteAsync(null);
		await ExecuteCargarLicenciasCommand();
	}

	public async Task ExecuteCargarLicenciasCommand()
	{
		try
		{
			var request = new DocenteIDRequest(_docenteID);
			var licencias = await _servicioLicencia.BuscarLicenciasSegunDocenteAsync(request);

			if (licencias.IsNullOrEmpty())
			{
				Message = "Este docente no tiene licencias registradas. Cargá la primera con «Registrar licencia».";
				HabilitarMessage = true;
				HabilitarDetalleLicencias = false;
			}
			else
			{
				Licencias = new ObservableCollection<LicenciaViewModel>(licencias.Select(x => new LicenciaViewModel(x)));

				Message = string.Empty;
				HabilitarMessage = false;
				HabilitarDetalleLicencias = true;
			}
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudieron cargar las licencias");
		}
	}

	#region CancelarCommandAsync
	private bool CanExecuteCancelarCommand(object? obj)
	{
		switch (obj)
		{
			case "Editar":
				return HabilitarUpsert && HabilitarEdicion && LicenciaSeleccionada is not null;

			case "Nueva":
				return HabilitarUpsert && HabilitarRegistro;

			default:
				return false;
		}
	}

	private async Task ExecuteCancelarCommand(object? obj)
	{
		await ExecuteCargarLicenciasCommand();

		switch (obj)
		{
			case "Editar":
				HabilitarUpsert = false;
				HabilitarEdicion = false;

				break;

			case "Nueva":
				HabilitarUpsert = false;
				HabilitarRegistro = false;

				break;

			default:
				return;
		}
	}
	#endregion

	#region Licencia aprobada
	/// <summary>
	/// Hay una licencia aprobada y sin finalizar seleccionada en el listado, y la sesión puede
	/// operar sobre ella. Gobierna el panel de reintegro y prórroga.
	/// </summary>
	public bool MostrarLicenciaEnCurso =>
		PuedeResolver() && HabilitarDetalleLicencias && !HabilitarEdicion && LicenciaSeleccionada is { EstaAprobada: true };

	// Cada acción del panel se ofrece sólo si el dominio la admite para la licencia elegida: la
	// prórroga suma días a un fin que existe, la fecha de fin se le pone a una indefinida y sólo
	// un artículo de plazo abierto puede quedar indefinido.
	public bool PuedeProrrogar =>
		MostrarLicenciaEnCurso && LicenciaSeleccionada is { EsIndefinida: false };

	public bool PuedeFijarFechaDeFin =>
		MostrarLicenciaEnCurso && LicenciaSeleccionada is { EsIndefinida: true };

	public bool PuedeDeclararIndefinida =>
		MostrarLicenciaEnCurso && LicenciaSeleccionada is { EsIndefinida: false, AdmiteIndefinida: true };

	private void NotificarLicenciaEnCurso()
	{
		OnPropertyChanged(nameof(MostrarLicenciaEnCurso));
		OnPropertyChanged(nameof(PuedeProrrogar));
		OnPropertyChanged(nameof(PuedeFijarFechaDeFin));
		OnPropertyChanged(nameof(PuedeDeclararIndefinida));
	}

	partial void OnLicenciaSeleccionadaChanged(LicenciaViewModel? value)
	{
		DiasDeProrroga = 1;
		FechaDeFin = null;
		NotificarLicenciaEnCurso();
	}

	// "Nueva" y "Editar" leen el estado de la licencia seleccionada, que cambia cuando el usuario
	// edita DENTRO de ella: el [NotifyCanExecuteChangedFor] de la propiedad sólo dispara al
	// reemplazar la instancia, y el botón quedaba con el valor de ese momento. Se escuchan los dos
	// eventos porque ErrorsChanged no alcanza: en un alta el [Required] del artículo nunca se
	// evaluó, y elegirlo no borra ningún error, así que no lo dispara.
	// La sobrecarga de dos parámetros suelta la instancia anterior para no dejarla suscripta.
	partial void OnLicenciaSeleccionadaChanged(LicenciaViewModel? oldValue, LicenciaViewModel? newValue)
	{
		if (oldValue is not null)
		{
			oldValue.ErrorsChanged -= AlCambiarLaLicenciaSeleccionada;
			oldValue.PropertyChanged -= AlCambiarLaLicenciaSeleccionada;
		}

		if (newValue is not null)
		{
			newValue.ErrorsChanged += AlCambiarLaLicenciaSeleccionada;
			newValue.PropertyChanged += AlCambiarLaLicenciaSeleccionada;
		}
	}

	private void AlCambiarLaLicenciaSeleccionada(object? remitente, EventArgs argumentos)
	{
		GuardarCommandAsync.NotifyCanExecuteChanged();

		// El régimen depende de los cargos del docente el día que empieza la licencia.
		if (HabilitarUpsert
			&& remitente is LicenciaViewModel licencia
			&& argumentos is System.ComponentModel.PropertyChangedEventArgs { PropertyName: nameof(LicenciaViewModel.FechaInicio) })
		{
			PedirRegimen(licencia);
		}
	}

	/// <summary>
	/// Pide a Core el régimen del docente para la fecha de inicio del formulario, para que proponga
	/// los plazos que el dominio va a exigir al guardar (un suplente: 6 días de matrimonio, no 15).
	/// </summary>
	/// <remarks>
	/// Si mientras tanto cambió la licencia o su fecha, la respuesta ya no corresponde y se descarta.
	/// Un error no bloquea el formulario: queda el régimen anterior y el dominio valida igual al guardar.
	/// </remarks>
	internal Task ConsultaDeRegimen { get; private set; } = Task.CompletedTask;

	// Las consultas comparten el DbContext de la pantalla, que no admite dos operaciones a la vez:
	// cada una espera a la anterior, y Guardar espera a la última.
	private void PedirRegimen(LicenciaViewModel licencia) =>
		ConsultaDeRegimen = ActualizarRegimenTrasAsync(ConsultaDeRegimen, licencia);

	private async Task ActualizarRegimenTrasAsync(Task anterior, LicenciaViewModel licencia)
	{
		await anterior;
		await ActualizarRegimenAsync(licencia);
	}

	private async Task ActualizarRegimenAsync(LicenciaViewModel licencia)
	{
		var fecha = licencia.FechaInicio;

		try
		{
			var regimen = await _servicioLicencia.ConsultarRegimenAsync(new ConsultarRegimenRequest(_docenteID, fecha));

			if (ReferenceEquals(LicenciaSeleccionada, licencia) && licencia.FechaInicio == fecha)
			{
				licencia.Regimen = regimen;
			}
		}
		catch (Exception)
		{
			// Sin régimen nuevo, el formulario propone el que tenía; Core lo resuelve al guardar.
		}
	}

	partial void OnHabilitarDetalleLicenciasChanged(bool value) =>
		NotificarLicenciaEnCurso();

	partial void OnHabilitarEdicionChanged(bool value) =>
		NotificarLicenciaEnCurso();
	#endregion

	#region GuardarCommandAsync
	/// <summary>
	/// Si la sesión puede resolver la licencia seleccionada: aprobarla o rechazarla, y una vez
	/// aprobada, finalizarla o cambiar su duración. Es el mismo permiso que exige
	/// <c>ServicioLicencia</c> según el artículo; la seguridad sigue en <c>Core</c>.
	/// </summary>
	private bool PuedeResolver() =>
		LicenciaSeleccionada is not null
		&& _sesion.TienePermiso(LicenciaSeleccionada.ResolucionAcademica ? Permiso.ResolverLicenciasAcademicas : Permiso.ResolverLicencias);

	// El artículo se pide aparte de HasErrors: en una solicitud nueva su [Required] todavía no se
	// evaluó, así que HasErrors es false sin artículo y la solicitud llegaba a Core vacía.
	private bool SolicitudCompleta() =>
		LicenciaSeleccionada is not null
		&& LicenciaSeleccionada.Articulo is not null
		&& !LicenciaSeleccionada.HasErrors;

	// Un mismo comando con nueve parámetros y dos permisos distintos: la guarda va por caso y no
	// envolviendo el CanExecute entero con Permite.
	private bool CanExecuteGuardarCommand(object? obj)
	{
		switch (obj)
		{
			case "Aprobar":
				return PuedeResolver() && HabilitarDetalleLicencias && !HabilitarEdicion && LicenciaSeleccionada is not null && LicenciaSeleccionada.Estado.Equals(EstadosDeLicencia.Pendiente);
			case "Rechazar":
				return PuedeResolver() && HabilitarDetalleLicencias && !HabilitarEdicion && LicenciaSeleccionada is not null && LicenciaSeleccionada.Estado.Equals(EstadosDeLicencia.Pendiente);
			case "Finalizar":
				return MostrarLicenciaEnCurso;
			case "Prorrogar":
				return PuedeProrrogar && DiasDeProrroga > 0;
			case "FijarFin":
				return PuedeFijarFechaDeFin && FechaDeFin.HasValue && FechaDeFin.Value.Date > DateTime.Today;
			case "Indefinida":
				return PuedeDeclararIndefinida;
			case "Editar":
				return _sesion.TienePermiso(Permiso.GestionarDocentes) && HabilitarUpsert && HabilitarEdicion && SolicitudCompleta();
			case "Nueva":
				return _sesion.TienePermiso(Permiso.GestionarDocentes) && HabilitarUpsert && HabilitarRegistro && SolicitudCompleta();
			case "Eliminar":
				return _sesion.TienePermiso(Permiso.GestionarDocentes) && HabilitarDetalleLicencias && !HabilitarEdicion && LicenciaSeleccionada is not null && LicenciaSeleccionada.Estado.Equals(EstadosDeLicencia.Pendiente);
			default:
				return false;
		}
	}

	/// <summary>
	/// Las escrituras de la pantalla: aprobar, rechazar, editar, registrar y eliminar la solicitud,
	/// y sobre una aprobada, registrar el reintegro, prorrogarla, fijarle fin o declararla indefinida.
	/// </summary>
	/// <remarks>
	/// <para>
	/// QUÉ PREGUNTA Y QUÉ NO. Antes las cinco abrían el mismo cartel —"¿Está seguro que
	/// desea…?", con ícono de información— así que la única irreversible no se distinguía de un
	/// alta. Ahora:
	/// </para>
	/// <list type="bullet">
	/// <item><b>Aprobar</b> y <b>rechazar</b> preguntan, sin rojo: sacan la licencia de
	/// Pendiente y después los dos botones se apagan, así que es una decisión de una sola vez.
	/// El diálogo dice qué pasa con los días.</item>
	/// <item><b>Editar</b> y <b>registrar</b> no preguntan: el usuario completó el formulario y
	/// apretó "Guardar"; la licencia queda pendiente y se puede volver a editar.</item>
	/// <item><b>Eliminar</b> pregunta en rojo y con la consecuencia: no se puede deshacer.</item>
	/// <item><b>Registrar el reintegro</b> pregunta, sin rojo: cierra la licencia y devuelve al
	/// docente a sus cátedras. Prorrogar, fijar el fin y declarar indefinida no preguntan: el dato
	/// se escribió en el panel y se puede volver a cambiar mientras la licencia no se finalice.</item>
	/// </list>
	/// </remarks>
	private async Task ExecuteGuardarCommandAsync(object? obj)
	{
		await ConsultaDeRegimen;

		// Se toma una vez: cada caso la lee después de esperar a Core, y la recarga del listado
		// reemplaza la selección. Los CanExecute ya exigen que haya una.
		if (LicenciaSeleccionada is not { } licencia)
		{
			return;
		}

		switch (obj)
		{
			case "Aprobar":
				if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
						titulo: $"Aprobar la licencia por {licencia.Denominacion.ToLowerInvariant()}",
						mensaje: $"Quedan concedidos {licencia.Dias} días desde el {licencia.FechaInicio.EnFormatoCorto()}. "
							   + "La licencia deja de estar pendiente y ya no se puede editar ni rechazar.",
						verbo: "Aprobar licencia")))
				{
					return;
				}

				try
				{
					var request = new ActualizarEstadoLicenciaRequest(LicenciaID: licencia.LicenciaID,
																	  DocenteID: _docenteID,
																	  Observacion: licencia.Observacion);
					await _servicioLicencia.AprobarLicencia(request);

					var aprobada = $"{licencia.Denominacion}, {licencia.Dias} días desde el {licencia.FechaInicio.EnFormatoCorto()}.";
					var impacto = await DescribirCatedrasSinCubrirAsync();

					_dialogService.MostrarInformacion(aprobada + impacto, "Licencia aprobada");
					await ExecuteCargarLicenciasCommand();
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo aprobar la licencia");
				}
				break;

			case "Finalizar":
				var mensajeDeReintegro = licencia.Vencida
					? $"La licencia terminó el {licencia.FechaFin?.EnFormatoCorto()} y queda finalizada con esa fecha. "
					: "Hoy queda como su último día de licencia. ";
				if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
						titulo: $"Registrar el reintegro de la licencia por {licencia.Denominacion.ToLowerInvariant()}",
						mensaje: mensajeDeReintegro
							   + "El docente vuelve a estar al frente de las cátedras que lo esperaban: las que quedaron sin nadie en funciones y las que cubría su suplente.",
						verbo: "Registrar reintegro")))
				{
					return;
				}

				await OperarSobreAprobadaAsync(
					() => _servicioLicencia.FinalizarLicencia(new FinalizarLicenciaRequest(licencia.LicenciaID, _docenteID)),
					"Reintegro registrado", "No se pudo registrar el reintegro");
				break;

			case "Prorrogar":
				var dias = DiasDeProrroga;
				await OperarSobreAprobadaAsync(
					() => _servicioLicencia.ExtenderLicencia(new ExtenderLicenciaRequest(licencia.LicenciaID, _docenteID, dias)),
					"Licencia prorrogada", "No se pudo prorrogar la licencia");
				break;

			case "FijarFin":
				var fechaDeFin = FechaDeFin!.Value;
				await OperarSobreAprobadaAsync(
					() => _servicioLicencia.FijarFechaFinLicencia(new FijarFechaFinLicenciaRequest(licencia.LicenciaID, _docenteID, fechaDeFin)),
					"Fecha de fin registrada", "No se pudo fijar la fecha de fin");
				break;

			case "Indefinida":
				await OperarSobreAprobadaAsync(
					() => _servicioLicencia.DeclararLicenciaIndefinida(new DeclararLicenciaIndefinidaRequest(licencia.LicenciaID, _docenteID)),
					"Licencia indefinida", "No se pudo declarar indefinida la licencia");
				break;

			case "Rechazar":
				if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
						titulo: $"Rechazar la licencia por {licencia.Denominacion.ToLowerInvariant()}",
						mensaje: "La solicitud queda rechazada y deja de estar pendiente: no se puede editar ni aprobar después. "
							   + "La observación que escribas queda como motivo.",
						verbo: "Rechazar licencia")))
				{
					return;
				}

				try
				{
					var request = new ActualizarEstadoLicenciaRequest(LicenciaID: licencia.LicenciaID,
																	  DocenteID: _docenteID,
																	  Observacion: licencia.Observacion);
					await _servicioLicencia.RechazarLicencia(request);

					_dialogService.MostrarInformacion($"{licencia.Denominacion}.", "Licencia rechazada");
					await ExecuteCargarLicenciasCommand();
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo rechazar la licencia");
				}
				break;

			case "Editar":
				try
				{
					var request = new ModificarLicenciaRequest(DocenteID: _docenteID,
															   LicenciaID: licencia.LicenciaID,
															   Articulo: licencia.Articulo ?? string.Empty,
															   Dias: licencia.Dias,
															   FechaInicio: licencia.FechaInicio,
															   Observacion: licencia.Observacion);
					await _servicioLicencia.ModificarLicencia(request);

					_dialogService.MostrarInformacion($"{licencia.Denominacion}, {licencia.Dias} días.", "Licencia actualizada");
					await ExecuteCargarLicenciasCommand();

					// Sólo si se guardó: con un rechazo el formulario queda abierto con lo cargado.
					HabilitarUpsert = false;
					HabilitarEdicion = false;
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo actualizar la licencia");
				}

				break;

			case "Nueva":
				try
				{
					var request = new NuevaSolicitudLicenciaRequest(DocenteID: _docenteID,
																	Articulo: licencia.Articulo ?? string.Empty,
																	FechaInicio: licencia.FechaInicio,
																	Dias: licencia.Dias,
																	Observacion: licencia.Observacion);
					await _servicioLicencia.SolicitarLicencia(request);

					_dialogService.MostrarInformacion($"{licencia.Denominacion}, {licencia.Dias} días desde el {licencia.FechaInicio.EnFormatoCorto()}. Queda pendiente de aprobación.", "Licencia registrada");
					await ExecuteCargarLicenciasCommand();

					// Sólo si se guardó: con un rechazo el formulario queda abierto con lo cargado.
					HabilitarUpsert = false;
					HabilitarRegistro = false;
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo registrar la licencia");
				}

				break;

			case "Eliminar":
				if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Destructiva(
						titulo: $"Eliminar la licencia por {licencia.Denominacion.ToLowerInvariant()}",
						consecuencia: $"Se borran los {licencia.Dias} días solicitados desde el {licencia.FechaInicio.EnFormatoCorto()} "
									+ "y la licencia desaparece del legajo. Esta acción no se puede deshacer.",
						verbo: "Eliminar licencia")))
				{
					return;
				}

				try
				{
					var request = new EliminarLicenciaRequest(LicenciaID: licencia.LicenciaID,
															  DocenteID: _docenteID);
					await _servicioLicencia.EliminarLicencia(request);

					_dialogService.MostrarInformacion($"{licencia.Denominacion}.", "Licencia eliminada");
					await ExecuteCargarLicenciasCommand();
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo eliminar la licencia");
				}

				break;
		}
	}

	/// <summary>
	/// Carga el panel de cátedras que quedaron sin docente en funciones y devuelve el texto que se
	/// suma al aviso de la aprobación.
	/// </summary>
	/// <remarks>
	/// La licencia ya quedó aprobada cuando esto corre: si la consulta falla, el aviso lo dice aparte
	/// en lugar de caer al <c>catch</c> de la aprobación, que la haría pasar por no aprobada.
	/// </remarks>
	private async Task<string> DescribirCatedrasSinCubrirAsync()
	{
		try
		{
			return CatedrasSinCubrirViewModel.DescribirImpacto(await CatedrasSinCubrir.CargarAsync(_docenteID));
		}
		catch (Exception)
		{
			CatedrasSinCubrir.Ocultar();
			return " No se pudo consultar qué cátedras quedaron sin docente en funciones: revisalo en Docentes.";
		}
	}

	/// <summary>
	/// Las cuatro operaciones sobre una licencia aprobada terminan igual: aviso, recarga del listado
	/// para que se vea el período nuevo, o el motivo del dominio si no se pudo.
	/// </summary>
	/// <remarks>
	/// El aviso nombra el artículo leído ANTES de recargar: la recarga reemplaza la colección y la
	/// selección del listado deja de apuntar a la licencia operada.
	/// </remarks>
	private async Task OperarSobreAprobadaAsync(Func<Task> operacion, string tituloExito, string tituloError)
	{
		var denominacion = LicenciaSeleccionada?.Denominacion ?? "La licencia";

		try
		{
			await operacion();

			_dialogService.MostrarInformacion($"{denominacion}.", tituloExito);
			await ExecuteCargarLicenciasCommand();
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, tituloError);
		}
	}
	#endregion

	#region EditarCommand
	private bool CanExecuteEditarCommand(object? obj)
	{
		switch (obj)
		{
			case "Editar":
				return HabilitarDetalleLicencias && LicenciaSeleccionada is not null && LicenciaSeleccionada.Estado.Equals(EstadosDeLicencia.Pendiente);
			default:
				return false;
		}
	}

	private void ExecuteEditarCommand(object? obj)
	{
		switch (obj)
		{
			case "Editar":
				HabilitarDetalleLicencias = false;
				HabilitarUpsert = true;
				HabilitarEdicion = true;

				if (LicenciaSeleccionada is not null)
				{
					PedirRegimen(LicenciaSeleccionada);
				}

				break;
		}
	}
	#endregion

	#region RegistrarCommand
	private bool CanExecuteRegistrarCommand(object? obj)
	{
		switch (obj)
		{
			case "Nueva":
				return !HabilitarRegistro;
			default:
				return false;
		}
	}

	private void ExecuteRegistrarCommand(object? obj)
	{
		switch (obj)
		{
			case "Nueva":
				HabilitarMessage = false;
				HabilitarDetalleLicencias = false;

				HabilitarUpsert = true;
				HabilitarRegistro = true;

				LicenciaSeleccionada = new LicenciaViewModel();
				PedirRegimen(LicenciaSeleccionada);

				break;
		}
	}
	#endregion
}