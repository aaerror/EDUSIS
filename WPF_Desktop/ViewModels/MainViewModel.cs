using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Core.ServicioUsuarios;
using Domain.Usuarios;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using WPF_Desktop.Navigation;
using WPF_Desktop.Security;
using WPF_Desktop.Shared;
using WPF_Desktop.Store.NavigationStore;
using WPF_Desktop.ViewModels.Usuarios;
using WPF_Desktop.ViewModels.Shared.Messages;
using WPF_Desktop.ViewModels.Alumnos;
using WPF_Desktop.ViewModels.Asistencias;
using WPF_Desktop.ViewModels.Cursos;
using WPF_Desktop.ViewModels.Docentes;
using WPF_Desktop.ViewModels.Documentacion;
using WPF_Desktop.ViewModels.Licencias;
using WPF_Desktop.ViewModels.Reportes;

namespace WPF_Desktop.ViewModels;

internal partial class MainViewModel : ObservableRecipient
{
	private readonly IServicioUsuario _servicioUsuario;
	private readonly ISesionUsuario _sesion;
	private readonly IDialogService _dialogos;
	private readonly AvisoStore _avisos;

	private MainWindowNavigationStore _navigationStore;
	private ModalWindowNavigationStore _modalNavigationStore;

	public ObservableObject ViewModelActual => _navigationStore.ViewModel;
	public ObservableObject ModalViewModelActual => _modalNavigationStore.ViewModel;

	public bool ModalEstaAbierto => _modalNavigationStore.EstaAbierto;

	/// <summary>
	/// Los avisos al pie. Los escribe <c>DialogService</c> desde cualquier pantalla y los dibuja
	/// el shell, que es el único lugar de la aplicación que sobrevive a la navegación.
	/// </summary>
	public ObservableCollection<Aviso> Avisos => _avisos.Avisos;

	/// <summary>
	/// Hay una sección abierta. Mientras sea falso, la ventana muestra la bienvenida en lugar
	/// de un área en blanco.
	/// </summary>
	public bool HayContenido => _navigationStore.ViewModel is not null;

	/// <summary>
	/// Nombre de la sección abierta, para la barra de título. Es la única pista de "dónde
	/// estoy" fuera del propio contenido.
	/// </summary>
	[ObservableProperty]
	private string _seccionActual = string.Empty;

	[ObservableProperty]
	private UsuarioViewModel? _usuarioViewModel;

	#region Commands
	public IRelayCommand GestionDocentesCommand { get; }
	public IRelayCommand GestionAlumnosCommand { get; }
	public IRelayCommand GestionCursosCommand { get; }
	public IRelayCommand AsistenciasCommand { get; }
	public IRelayCommand LicenciasPendientesCommand { get; }
	public IRelayCommand GestionUsuariosCommand { get; }
	public IRelayCommand GestionDocumentacionCommand { get; }
	public IRelayCommand GestionReportesCommand { get; }
	public IRelayCommand CerrarSesionCommand { get; }
	public IRelayCommand SalirCommand { get; }
	#endregion

	#region AsyncCommands
	public IAsyncRelayCommand CargarUsuarioAsyncCommand { get; }
	#endregion


	public MainViewModel(MainWindowNavigationStore navigationStore,
						 ModalWindowNavigationStore modalNavigationStore,
						 IServicioUsuario servicioUsuario,
						 INavigationService<GestionDocentesViewModel> docentesNavigationService,
						 INavigationService<GestionAlumnosViewModel> alumnosNavigationService,
						 INavigationService<GestionCursosViewModel> cursosNavigationService,
						 INavigationService<AsistenciasViewModel> asistenciasNavigationService,
						 INavigationService<LicenciasPendientesViewModel> licenciasPendientesNavigationService,
						 INavigationService<GestionUsuariosViewModel> usuariosNavigationService,
						 INavigationService<GestionDocumentacionViewModel> documentacionNavigationService,
						 INavigationService<GestionReportesViewModel> reportesNavigationService,
						 ISesionUsuario sesion,
						 IDialogService dialogos,
						 AvisoStore avisos,
						 IMessenger messenger)
		: base(messenger)
	{
		_navigationStore = navigationStore;
		_modalNavigationStore = modalNavigationStore;
		_servicioUsuario = servicioUsuario;
		_sesion = sesion;
		_dialogos = dialogos;
		_avisos = avisos;

		// Cada entrada del menú se habilita por PERMISO, no por rol: mover una atribución es un
		// cambio en Domain.Usuarios.Rol y no acá. Sin sesión iniciada no hay permisos, así que
		// todas quedan deshabilitadas por omisión.
		// Docentes acepta también ResolverLicencias, por el mismo motivo que Cursos abajo: las
		// licencias son un drill-down de Docentes, y Secretaría Académica, que las resuelve, no
		// tiene GestionarDocentes. Adentro, cada comando de legajo sigue exigiendo el suyo.
		GestionDocentesCommand = new RelayCommand(() => Navegar(docentesNavigationService, "Docentes"),
												  () => _sesion.TienePermiso(Permiso.GestionarDocentes)
													 || _sesion.TienePermiso(Permiso.ResolverLicencias));
		GestionAlumnosCommand = new RelayCommand(() => Navegar(alumnosNavigationService, "Alumnos"),
												 () => _sesion.TienePermiso(Permiso.GestionarAlumnos));
		// Cursos acepta también CargarCalificaciones: la pantalla de calificaciones es un
		// drill-down de Cursos → Divisiones → Cursantes, así que exigir sólo GestionarCursos deja
		// a Preceptoría autorizada por Core para cargar notas y sin camino para llegar a hacerlo.
		// Es el mismo defecto de forma que la raíz Asistencias cerró para TomarAsistencia,
		// resuelto acá con el OR de Documentación y Reportes en vez de con una raíz nueva.
		// Contrapartida asumida: Preceptoría ve el árbol entero de Cursos —registrar curso,
		// currículas, cátedras— y Core le va a rechazar esas operaciones una por una, porque los
		// comandos de las pantallas no consultan permisos: sólo el menú.
		//
		// Preceptoría es hoy el único rol que necesita este OR. Docente también carga
		// calificaciones, pero con el CRUD total sobre lo académico tiene GestionarCursos propio,
		// así que para ese rol la segunda condición es redundante. No se quita: lo que gobierna la
		// raíz es el permiso, no el rol, y mover una atribución no debería apagar una pantalla.
		GestionCursosCommand = new RelayCommand(() => Navegar(cursosNavigationService, "Cursos"),
												() => _sesion.TienePermiso(Permiso.GestionarCursos)
												   || _sesion.TienePermiso(Permiso.CargarCalificaciones));
		AsistenciasCommand = new RelayCommand(() => Navegar(asistenciasNavigationService, "Asistencias"),
											  () => _sesion.TienePermiso(Permiso.TomarAsistencia));

		// OR de los dos permisos de resolución: la bandeja muestra a cada sesión las que puede
		// decidir, y una sesión con uno solo de los dos tiene qué resolver.
		LicenciasPendientesCommand = new RelayCommand(() => Navegar(licenciasPendientesNavigationService, "Licencias"),
													  () => _sesion.TienePermiso(Permiso.ResolverLicencias)
														 || _sesion.TienePermiso(Permiso.ResolverLicenciasAcademicas));

		// La séptima raíz. AdministrarUsuarios y AsignarRoles no habilitaban ninguna entrada de
		// menú: los dos casos de uso de roles están guardados por permiso y sólo esta pantalla los llama.
		//
		// Gobierna por AdministrarUsuarios y NO por el OR con AsignarRoles, a diferencia de Cursos,
		// Documentación y Asistencias. El motivo: la pantalla hace dos cosas y el alta de cuentas es
		// la que no se puede hacer en otro lado, mientras que AsignarRoles sin AdministrarUsuarios no
		// es una combinación que ningún rol tenga. Si alguna vez la hubiera, el OR es la respuesta.
		GestionUsuariosCommand = new RelayCommand(() => Navegar(usuariosNavigationService, "Usuarios"),
												  () => _sesion.TienePermiso(Permiso.AdministrarUsuarios));

		// Las dos secciones de emisión se abren con CUALQUIERA de los permisos de su familia: la
		// emisión está partida entre Secretaría, Secretaría Académica y Preceptoría, y exigir uno
		// solo dejaría a los otros actores sin poder abrir la pantalla para emitir justamente lo
		// que sí pueden. Las operaciones de adentro siguen guardadas una por una en Core: llegar a
		// la pantalla no autoriza nada.
		GestionDocumentacionCommand = new RelayCommand(() => Navegar(documentacionNavigationService, "Documentación"),
													   () => _sesion.TienePermiso(Permiso.GenerarDocumentos)
														  || _sesion.TienePermiso(Permiso.GenerarConstanciaEscolaridad)
														  || _sesion.TienePermiso(Permiso.GenerarDocumentosAsistencia)
														  || _sesion.TienePermiso(Permiso.GenerarDocumentosAcademicos));
		GestionReportesCommand = new RelayCommand(() => Navegar(reportesNavigationService, "Reportes"),
												  () => _sesion.TienePermiso(Permiso.GenerarReportes)
													 || _sesion.TienePermiso(Permiso.GenerarReportesDeCursada)
													 || _sesion.TienePermiso(Permiso.GenerarReportesAcademicos));
		CargarUsuarioAsyncCommand = new AsyncRelayCommand(CargarUsuarioAsync);

		// Las dos salidas no se guardan por permiso: cerrar la sesión propia y apagar la aplicación
		// no son casos de uso del RBAC, y un usuario al que no se le permitiera salir quedaría
		// encerrado en la ventana.
		CerrarSesionCommand = new RelayCommand(CerrarSesion);
		SalirCommand = new RelayCommand(Salir);

		_navigationStore.ViewModelChanged += OnViewModelChanged;
		_modalNavigationStore.ViewModelChanged += OnModalViewModelChanged;
		_sesion.Cambio += OnSesionCambio;
	}

	private async Task CargarUsuarioAsync()
	{
		// https://formatexception.com/category/mvvm/
		UsuarioViewModel = new UsuarioViewModel(_servicioUsuario, _sesion);
	}

	/// <summary>
	/// Al iniciar o cerrar sesión los permisos cambian, pero <c>RelayCommand</c> no reevalúa su
	/// <c>CanExecute</c> por su cuenta: hay que avisarle. Sin esto el menú queda congelado en el
	/// estado que tenía al construirse el ViewModel —es decir, todo deshabilitado—.
	/// </summary>
	private void OnSesionCambio()
	{
		GestionDocentesCommand.NotifyCanExecuteChanged();
		GestionAlumnosCommand.NotifyCanExecuteChanged();
		GestionCursosCommand.NotifyCanExecuteChanged();
		AsistenciasCommand.NotifyCanExecuteChanged();
		LicenciasPendientesCommand.NotifyCanExecuteChanged();
		GestionUsuariosCommand.NotifyCanExecuteChanged();
		GestionDocumentacionCommand.NotifyCanExecuteChanged();
		GestionReportesCommand.NotifyCanExecuteChanged();
	}

	/// <summary>
	/// Cierra la sesión y vuelve a la pantalla de acceso, con la aplicación abierta, para que entre
	/// otro usuario.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Es el caso del cambio de turno en la misma máquina, y hasta acá no existía: la única salida
	/// del menú era <see cref="Salir"/>, que apaga el proceso, así que cambiar de usuario obligaba a
	/// volver a arrancar la aplicación.
	/// </para>
	/// <para>
	/// Confirma con <c>Revisar</c> y no con <c>Destructiva</c>: el botón rojo de
	/// <c>SolicitudDeDialogo.Destructiva</c> es para lo que no se puede deshacer, y acá lo único que
	/// se pierde es un formulario a medio llenar. Lo que sí se dice es que la aplicación NO se
	/// cierra, porque es la diferencia con el botón de al lado.
	/// </para>
	/// </remarks>
	private void CerrarSesion()
	{
		if (!_dialogos.ConfirmarAccion(SolicitudDeDialogo.Revisar(
				titulo: "Cerrar la sesión",
				mensaje: "Se vuelve a la pantalla de acceso para que entre otro usuario y la aplicación sigue "
					   + "abierta. Lo que esté a medio cargar en la pantalla abierta se pierde: sólo queda "
					   + "guardado lo que ya confirmaste.",
				verbo: "Cerrar la sesión")))
		{
			return;
		}

		Desconectar();
		Messenger.Send(FinDeSesionMessage.CambioDeUsuario);
	}

	/// <summary>
	/// Cierra la sesión y la aplicación.
	/// </summary>
	/// <remarks>
	/// Ya no apaga por su cuenta. Llamaba a <c>_sesion.Cerrar()</c> y a
	/// <c>Application.Current.Shutdown(0)</c> acá mismo, y con el relogin eso pasó a ser un segundo
	/// camino de salida en competencia con el de <c>App</c>: el <c>Shutdown</c> cierra las ventanas,
	/// el <c>Closed</c> de <c>MainWindow</c> despierta al ciclo de sesión, y entonces hay dos
	/// decisiones de apagado tomándose sobre el mismo cierre. Ahora las dos salidas declaran su
	/// intención por el mensajero y <c>App</c> es el único que apaga.
	/// </remarks>
	private void Salir()
	{
		if (!_dialogos.ConfirmarAccion(SolicitudDeDialogo.Destructiva(
				titulo: "Cerrar la sesión y salir de EDUSIS",
				consecuencia: "Se cierra la aplicación. Lo que esté a medio cargar en la pantalla abierta se pierde: "
							+ "sólo queda guardado lo que ya confirmaste.",
				verbo: "Salir de EDUSIS")))
		{
			return;
		}

		Desconectar();
		Messenger.Send(FinDeSesionMessage.SalidaDeLaAplicacion);
	}

	/// <summary>
	/// Suelta las suscripciones de este ViewModel antes de que su ventana desaparezca.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Sin esto el cambio de usuario filtra un <c>MainViewModel</c> por sesión, y no de forma
	/// inocua. <c>ISesionUsuario.Cambio</c> es un <c>event Action</c> normal —referencia
	/// <b>fuerte</b>—, y la sesión es <c>Singleton</c>: el ViewModel de la ventana ya cerrada queda
	/// colgado del singleton para siempre, y el <c>Iniciar(...)</c> del usuario siguiente corre
	/// <see cref="OnSesionCambio"/> sobre todos los ViewModels muertos acumulados. Lo mismo con los
	/// dos <c>*NavigationStore</c>, que también son <c>Singleton</c> con eventos fuertes.
	/// </para>
	/// <para>
	/// El agujero es general —los stores reemplazan el ViewModel saliente sin desuscripción—, pero
	/// era latente porque nada sobrevivía a la navegación: <c>WeakReferenceMessenger</c> usa
	/// referencias débiles y ningún ViewModel de pantalla tiene timers. El cambio de usuario lo vuelve
	/// real para el shell, que es el único ViewModel suscripto a eventos fuertes. Esto lo cierra sólo
	/// para el shell; el contrato general —o los ViewModels son <c>IDisposable</c> y el store los
	/// libera, o se documenta que no pueden tener estado liberable— sigue sin escribirse.
	/// </para>
	/// <para>
	/// El orden importa: se desuscribe ANTES de mandar el mensaje, así el <c>Cerrar()</c> de la
	/// sesión que hace <c>App</c> a continuación ya no llega hasta acá. Un
	/// <c>NotifyCanExecuteChanged</c> sobre los comandos de una ventana que se está cerrando no
	/// rompe nada, pero tampoco tiene a quién avisarle.
	/// </para>
	/// </remarks>
	private void Desconectar()
	{
		_navigationStore.ViewModelChanged -= OnViewModelChanged;
		_modalNavigationStore.ViewModelChanged -= OnModalViewModelChanged;
		_sesion.Cambio -= OnSesionCambio;

		Messenger.UnregisterAll(this);
	}

	/// <summary>
	/// Navega y deja registrado el nombre de la sección para la barra de título.
	/// </summary>
	private void Navegar(INavigationService servicio, string seccion)
	{
		servicio.Navigate();
		SeccionActual = seccion;
	}

	private void OnViewModelChanged()
	{
		OnPropertyChanged(nameof(ViewModelActual));
		OnPropertyChanged(nameof(HayContenido));
	}

	private void OnModalViewModelChanged()
	{
		OnPropertyChanged(nameof(ModalViewModelActual));
		OnPropertyChanged(nameof(ModalEstaAbierto));
	}
}