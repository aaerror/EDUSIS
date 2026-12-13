using WPF_Desktop.Security;
using Domain.Usuarios;
using Core.Shared.Seguridad;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioAlumnos;
using Core.ServicioAlumnos.DTOs.Requests;
using Core.ServicioCursantes.DTOs.Requests;
using Core.ServicioCursantes;
using Core.ServicioCursos;
using Core.ServicioDivisiones.DTOs.Requests;
using Core.ServicioDivisiones;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Cursos.Divisiones;
using WPF_Desktop.ViewModels.Cursos;

namespace WPF_Desktop.ViewModels.Alumnos;

internal partial class InscripcionAlumnoViewModel : ObservableObject, IUbicacion
{
	private readonly ISesionActual _sesion;

	#region Servicios
	private readonly IServicioCurso _servicioCursos;
	private readonly IServicioCursante _servicioCursantes;
	private readonly IServicioDivision _servicioDivisiones;
	private readonly IServicioAlumno _servicioAlumnos;
	private readonly IDialogService _dialogService;
	#endregion

	#region Stores
	private readonly LegajoStore _legajoStore;
	private readonly CicloLectivoStore _cicloLectivoStore;
	#endregion

	#region Notifications
	[ObservableProperty]
	private string _message = string.Empty;

	[ObservableProperty]
	private bool _habilitarMessage;
	#endregion

	[NotifyCanExecuteChangedFor(nameof(InscribirCommand))]
	[ObservableProperty]
	private CursoViewModel? _curso;

	[NotifyCanExecuteChangedFor(nameof(InscribirCommand))]
	[ObservableProperty]
	private DivisionViewModel? _division;

	[ObservableProperty]
	private bool _esRecursante;

	/// <summary>
	/// Fecha de inicio de la cursada: la ingresa el usuario, con la de hoy precargada.
	/// </summary>
	[ObservableProperty]
	private DateTime _fechaInicio = DateTime.Today;

	#region ENCUADRE ETARIO
	/// <summary>
	/// La edad del alumno contra la que espera el grado elegido, como en el paso 02 del alta. Advierte,
	/// no bloquea: nada de esto deshabilita "Inscribir".
	/// </summary>
	[ObservableProperty]
	private string _encuadreMedicion = string.Empty;

	[ObservableProperty]
	private string _encuadreDesvio = string.Empty;

	[ObservableProperty]
	private string _encuadreGuia = string.Empty;

	private void MostrarEncuadre(RedaccionDeEncuadre redaccion)
	{
		EncuadreMedicion = redaccion.Medicion;
		EncuadreDesvio = redaccion.Desvio;
		EncuadreGuia = redaccion.Guia;
	}
	#endregion

	public ObservableCollection<CursoViewModel> Cursos { get; } = new();
	public ObservableCollection<DivisionViewModel> Divisiones { get; } = new();

	/// <summary>
	/// Ciclo lectivo de la inscripción: sale de <see cref="CicloLectivoStore"/>, no se tipea acá.
	/// </summary>
	public string Periodo => _cicloLectivoStore.CicloLectivo;

	public IAsyncRelayCommand InscribirCommand { get; }

	/// <summary>Carga de los cursos; su <c>IsRunning</c> es el velo de carga de la pantalla.</summary>
	public IAsyncRelayCommand CargarCommandAsync { get; }
	public IRelayCommand VolverCommand { get; }

	public IReadOnlyList<Migaja> Ruta { get; }


	public InscripcionAlumnoViewModel(IServicioCurso servicioCursos,
									  IServicioCursante servicioCursantes,
									  IServicioDivision servicioDivisiones,
									  IDialogService dialogService,
									  INavigationService<GestionAlumnosViewModel> gestionAlumnosNavigationService,
									  LegajoStore legajoStore,
									  CicloLectivoStore cicloLectivoStore, ISesionActual sesion,
									  IServicioAlumno servicioAlumnos)
	{
		_servicioAlumnos = servicioAlumnos;
		_sesion = sesion;
		_servicioCursos = servicioCursos;
		_servicioCursantes = servicioCursantes;
		_servicioDivisiones = servicioDivisiones;
		_dialogService = dialogService;
		_legajoStore = legajoStore;
		_cicloLectivoStore = cicloLectivoStore;

		VolverCommand = new RelayCommand(gestionAlumnosNavigationService.Navigate);

		Ruta = new[]
		{
			Migaja.Hacia("ALUMNOS", VolverCommand),
			Migaja.Actual("INSCRIPCIÓN")
		};

		InscribirCommand = new AsyncRelayCommand(ExecuteInscribirCommandAsync, _sesion.Permite(Permiso.InscribirCursantes, CanExecuteInscribirCommand));

		// Las asignaciones a propiedades con [NotifyCanExecuteChangedFor] van DESPUÉS de crear el comando.
		HabilitarMessage = false;

		CargarCommandAsync = new AsyncRelayCommand(ActualizarCursosAsync);
		CargarCommandAsync.Execute(null);
	}

	#region Cursos y divisiones
	private async Task ActualizarCursosAsync()
	{
		try
		{
			var cursos = await _servicioCursos.ListarCursosAsync();

			Cursos.Clear();
			foreach (var curso in cursos)
			{
				Cursos.Add(new CursoViewModel(curso));
			}
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudieron cargar los cursos");
		}
	}

	partial void OnCursoChanged(CursoViewModel? value)
	{
		Division = null;
		Divisiones.Clear();
		MostrarEncuadre(RedaccionDeEncuadre.Vacia);

		if (value is not null)
		{
			_ = CargarDivisionesAsync(value.CursoID);
		}
	}

	private async Task CargarDivisionesAsync(Guid cursoID)
	{
		try
		{
			var divisiones = await _servicioDivisiones.ListarDivisionesAsync(new ListarDivisionesRequest(cursoID, Periodo));

			// El usuario pudo cambiar de curso mientras la consulta estaba en vuelo.
			if (Curso is null || Curso.CursoID != cursoID)
			{
				return;
			}

			Divisiones.Clear();
			foreach (var division in divisiones)
			{
				Divisiones.Add(new DivisionViewModel(division));
			}
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudieron cargar las divisiones del curso");
		}

		// Después de las divisiones y no en paralelo: las dos consultas comparten el DbContext de
		// la pantalla, que no admite dos operaciones a la vez.
		await CargarEncuadreAsync(cursoID);
	}

	/// <remarks>
	/// Sin diálogo de error: la franja es una advertencia, y si la consulta falla la inscripción
	/// sigue siendo posible. Queda vacía, igual que sin curso elegido.
	/// </remarks>
	private async Task CargarEncuadreAsync(Guid cursoID)
	{
		if (_legajoStore.PersonaID is not Guid alumnoID || Curso is null || Curso.CursoID != cursoID)
		{
			return;
		}

		var curso = Curso;

		try
		{
			var encuadre = await _servicioAlumnos.ConsultarEncuadreEtarioAsync(new ConsultarEncuadreEtarioRequest(alumnoID, curso.NivelEducativo, curso.Grado));

			if (ReferenceEquals(Curso, curso))
			{
				MostrarEncuadre(RedaccionDeEncuadre.De(encuadre, curso.NivelEducativo, curso.Grado));
			}
		}
		catch (Exception)
		{
			MostrarEncuadre(RedaccionDeEncuadre.Vacia);
		}
	}
	#endregion

	#region InscribirCommand
	private bool CanExecuteInscribirCommand() =>
		Curso is not null && Division is not null;

	private async Task ExecuteInscribirCommandAsync()
	{
		if (Curso is null || Division is null)
		{
			return;
		}

		// Con PersonaID tipado como Guid no nulable, llegar acá sin alumno elegido mandaba
		// Guid.Empty a Core, que lo rechazaba con un mensaje que no explicaba que faltaba el alumno.
		if (_legajoStore.PersonaID is null)
		{
			MostrarMensaje("Debe buscar y seleccionar un alumno antes de inscribirlo en una división.");

			return;
		}

		try
		{
			string destino = $"{Grados.Decir(Curso.Grado)} {Division.Descripcion} ({Periodo})";

			// El cupo y la inscripción duplicada los valida Core: acá sólo se muestra la excepción.
			var request = new RegistrarCursanteRequest(Curso.CursoID, Division.DivisionID, _legajoStore.PersonaID.Value, Periodo, FechaInicio, EsRecursante);
			await _servicioCursantes.InscribirCursanteAsync(request);

			EsRecursante = false;
			FechaInicio = DateTime.Today;
			Curso = null;
			Message = string.Empty;
			HabilitarMessage = false;

			_dialogService.MostrarInformacion($"Quedó inscripto en {destino}.", "Alumno inscripto");
		}
		catch (Exception ex)
		{
			// El error de Core —cupo lleno, inscripción duplicada— va al diálogo y no al aviso
			// ámbar: antes el éxito y el fallo se escribían en el MISMO cartel, con el mismo
			// color, así que "se inscribió" y "no se pudo inscribir" se veían igual.
			_dialogService.MostrarError(ex.Message, "No se pudo inscribir el alumno");
		}
	}
	#endregion

	/// <summary>
	/// El aviso en línea de la pantalla. Queda sólo para lo que le falta al usuario —elegir un
	/// alumno, por ejemplo—, no para errores ni para éxitos.
	/// </summary>
	private void MostrarMensaje(string mensaje)
	{
		Message = mensaje;
		HabilitarMessage = true;
	}
}
