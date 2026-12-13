using WPF_Desktop.Security;
using Domain.Usuarios;
using Core.Shared.Seguridad;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioAlumnos.DTOs.Requests;
using Core.ServicioAlumnos;
using Core.ServicioCursos;
using Core.ServicioDivisiones.DTOs.Requests;
using Core.ServicioDivisiones;
using Core.Shared.DTOs.Personas.Requests;
using Core.Shared.DTOs.Personas.Responses;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System;
using WPF_Desktop.ViewModels.Cursos.Divisiones;
using WPF_Desktop.ViewModels.Cursos;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Shared;

namespace WPF_Desktop.ViewModels.Alumnos;

internal partial class RegistrarAlumnoViewModel : ObservableValidator, IUbicacion
{
	private readonly ISesionActual _sesion;

	private readonly IServicioAlumno _servicioAlumnos;
	private readonly IServicioCurso _servicioCursos;
	private readonly IServicioDivision _servicioDivisiones;
	private readonly IDialogService _dialogService;
	private readonly CicloLectivoStore _cicloLectivoStore;
	private readonly LegajoStore _legajoStore;
	private readonly INavigationService _perfilNavigationService;

	#region ViewModels
	[ObservableProperty]
	private InformacionPersonalViewModel _informacionPersonal;

	[ObservableProperty]
	private DomicilioViewModel _domicilio;

	[ObservableProperty]
	private ContactoViewModel _contacto;

	[NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
	[ObservableProperty]
	private CursoViewModel? _curso;

	[NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
	[ObservableProperty]
	private DivisionViewModel? _division;
	#endregion

	[Required(AllowEmptyStrings = false, ErrorMessage = "Debe ingresar el año en el que desea inscribir el alumno.")]
	[RegularExpression(@"^(20)\d{2}$", ErrorMessage = "Formato inválido del año. Puede ingresar un año comprendido entre el 2000 y el 2099.")]
	[NotifyDataErrorInfo]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
	[ObservableProperty]
	private string _periodo = string.Empty;

	/// <summary>
	/// Fecha de inicio de la cursada: la ingresa el usuario, con la de hoy precargada.
	/// </summary>
	[ObservableProperty]
	private DateTime _fechaInicio = DateTime.Today;

	[ObservableProperty]
	private int _tab = 0;

	/// <summary>
	/// Cuántos datos del paso 1 tienen un formato que el dominio va a rechazar (documento, correo,
	/// fecha posterior a hoy). El motivo está debajo de cada campo; esto avisa que hay que buscarlo.
	/// </summary>
	[ObservableProperty]
	private string _erroresDelPaso = string.Empty;


	#region ENCUADRE ETARIO
	/// <summary>
	/// La comparación entre la edad del alumno y la que el grado elegido espera, lista para
	/// mostrar. Vacía mientras no haya curso elegido: sin grado no hay con qué comparar.
	/// </summary>
	/// <remarks>
	/// <para>
	/// <strong>Se muestra la comparación y no el veredicto</strong>, y es la decisión de diseño de
	/// esta franja. Un "el alumno tiene sobreedad" dice que hay algo raro pero no su forma, y se
	/// lee como un error aunque la regla no bloquee nada; "14 años · 1° Año de Secundaria espera
	/// 12 · +2" deja que quien inscribe juzgue la trayectoria, que es exactamente el motivo por el
	/// que <c>EdadEscolar</c> advierte en lugar de rechazar.
	/// </para>
	/// <para>
	/// El cálculo NO vive acá: la edad, la edad esperada, el desvío y el veredicto los da
	/// <c>EncuadresEtarios.Evaluar</c> de <c>Core</c>, que aplica <c>EdadEscolar</c> del dominio.
	/// Este ViewModel sólo redacta: acá no se reimplementa ninguna regla en la presentación, ni se
	/// deriva ningún umbral ni ninguna edad esperada.
	/// </para>
	/// <para>
	/// Es una llamada estática y no una consulta del servicio porque los dos datos ya están en
	/// memoria —la fecha de nacimiento se cargó en el paso 01 y el curso se elige en el paso 02— y
	/// la advertencia tiene que aparecer al elegir, antes de confirmar, sin tocar la base.
	/// </para>
	/// </remarks>
	[ObservableProperty]
	private string _encuadreMedicion = string.Empty;

	/// <summary>Los años de desvío con signo (<c>+2</c>, <c>-1</c>, <c>0</c>), para la insignia.</summary>
	[ObservableProperty]
	private string _encuadreDesvio = string.Empty;

	/// <summary>
	/// Qué hacer con el desvío. Vacía cuando la edad está encuadrada, y es lo que decide si
	/// aparece la superficie de aviso: la vista enlaza su visibilidad a que este texto exista.
	/// </summary>
	/// <remarks>
	/// <strong>Los dos desvíos comparten color pero no texto, porque no comparten causa
	/// probable.</strong> La sobreedad suele ser una trayectoria real —repitencia, reingreso,
	/// escolarización tardía— y lo que corresponde es mirar el legajo; la edad por debajo de lo
	/// esperado casi nunca es una trayectoria y casi siempre es un error de tipeo en la fecha de
	/// nacimiento. Un solo mensaje para los dos casos mandaría a revisar lo que no hay que revisar
	/// en la mitad de las veces.
	/// </remarks>
	[ObservableProperty]
	private string _encuadreGuia = string.Empty;

	/// <summary>
	/// Rearma la franja. Se llama al elegir curso y al entrar al paso 02, porque el usuario puede
	/// volver con "Atrás" y corregir la fecha de nacimiento con el curso ya elegido.
	/// </summary>
	private void RecalcularEncuadre()
	{
		var grado = Curso?.Grado;
		var nivel = Curso?.NivelEducativo;
		var nacimiento = InformacionPersonal?.FechaNacimiento;

		// Sin fecha todavía no hay edad que comparar.
		var redaccion = string.IsNullOrWhiteSpace(grado) || string.IsNullOrWhiteSpace(nivel) || nacimiento is null
			? RedaccionDeEncuadre.Vacia
			: RedaccionDeEncuadre.De(EncuadresEtarios.Evaluar(nacimiento.Value, nivel, grado), nivel, grado);

		EncuadreMedicion = redaccion.Medicion;
		EncuadreDesvio = redaccion.Desvio;
		EncuadreGuia = redaccion.Guia;
	}

	partial void OnTabChanged(int value) =>
		RecalcularEncuadre();
	#endregion

	public ObservableCollection<CursoViewModel> Cursos { get; } = new();
	public ObservableCollection<DivisionViewModel> Divisiones { get; } = new();

	#region Commands
	public IRelayCommand AtrasCommand { get; }
	public IAsyncRelayCommand ContinuarCommand { get; }
	public IAsyncRelayCommand GuardarCommand { get; }
	public IRelayCommand VolverCommand { get; }
	#endregion

	public IReadOnlyList<Migaja> Ruta { get; }

	#region AsyncCommands
	public IAsyncRelayCommand ActualizarCursosAsyncCommand;
	#endregion


	public RegistrarAlumnoViewModel(IServicioAlumno servicioAlumnos,
									IServicioCurso servicioCursos,
									IServicioDivision servicioDivisiones,
									IDialogService dialogService,
									INavigationService<GestionAlumnosViewModel> gestionAlumnosNavigationService,
									CicloLectivoStore cicloLectivoStore, ISesionActual sesion,
									INavigationService<PerfilAlumnoViewModel> perfilNavigationService,
									LegajoStore legajoStore)
	{
		_legajoStore = legajoStore;
		_perfilNavigationService = perfilNavigationService;
		_sesion = sesion;
		_servicioAlumnos = servicioAlumnos;
		_dialogService = dialogService;
		_servicioCursos = servicioCursos;
		_servicioDivisiones = servicioDivisiones;
		_cicloLectivoStore = cicloLectivoStore;

		_informacionPersonal = new(null);
		_domicilio = new(null);
		_contacto = new(null);

		VolverCommand = new RelayCommand(gestionAlumnosNavigationService.Navigate);

		Ruta = new[]
		{
			Migaja.Hacia("ALUMNOS", VolverCommand),
			Migaja.Actual("ALTA")
		};

		AtrasCommand = new RelayCommand(ExecuteAtrasCommand, CanExecuteAtrasCommand);
		ContinuarCommand = new AsyncRelayCommand(ExecuteContinuarCommand, CanExecuteContinuarCommand);
		GuardarCommand = new AsyncRelayCommand(ExecuteGuardarCommandAsync, _sesion.Permite(Permiso.GestionarAlumnos, _sesion.Permite(Permiso.InscribirCursantes, CanExecuteGuardarCommand)));

		ActualizarCursosAsyncCommand = new AsyncRelayCommand(ActualizarCursos);

		// Después de crear los comandos: SuscribirValidacion notifica a ContinuarCommand, que acá
		// todavía no existiría.
		SuscribirValidacion(_informacionPersonal);
		SuscribirValidacion(_domicilio);
		SuscribirValidacion(_contacto);

		// Las propiedades con [NotifyCanExecuteChangedFor] se asignan DESPUÉS de crear los comandos.
		Periodo = _cicloLectivoStore.CicloLectivo;

		_ = ActualizarCursos();
	}

	#region Reevaluación de ContinuarCommand
	// CanExecuteContinuarCommand lee HasErrors de los tres sub-ViewModels, y esos cambian cuando el
	// usuario tipea DENTRO de ellos, no cuando se reasigna la propiedad del padre. Un
	// [NotifyCanExecuteChangedFor] sobre InformacionPersonal/Domicilio/Contacto sólo dispararía al
	// cambiar la instancia entera, así que el botón quedaba con el estado de la última reasignación.
	// La suscripción a ErrorsChanged es lo que lo mantiene al día.
	private void SuscribirValidacion(ObservableValidator? validable)
	{
		if (validable is not null)
		{
			validable.ErrorsChanged += AlCambiarLosErrores;
		}
	}

	private void DesuscribirValidacion(ObservableValidator? validable)
	{
		if (validable is not null)
		{
			validable.ErrorsChanged -= AlCambiarLosErrores;
		}
	}

	private void AlCambiarLosErrores(object? remitente, DataErrorsChangedEventArgs argumentos) =>
		ContinuarCommand.NotifyCanExecuteChanged();

	// El overload de dos parámetros permite soltar el handler de la instancia vieja; sin eso cada
	// reasignación (las de ExecuteGuardarCommandAsync al limpiar el formulario) dejaría un
	// suscriptor colgado del objeto anterior.
	partial void OnInformacionPersonalChanged(InformacionPersonalViewModel? oldValue, InformacionPersonalViewModel newValue)
	{
		DesuscribirValidacion(oldValue);
		SuscribirValidacion(newValue);
		ContinuarCommand.NotifyCanExecuteChanged();
	}

	partial void OnDomicilioChanged(DomicilioViewModel? oldValue, DomicilioViewModel newValue)
	{
		DesuscribirValidacion(oldValue);
		SuscribirValidacion(newValue);
		ContinuarCommand.NotifyCanExecuteChanged();
	}

	partial void OnContactoChanged(ContactoViewModel? oldValue, ContactoViewModel newValue)
	{
		DesuscribirValidacion(oldValue);
		SuscribirValidacion(newValue);
		ContinuarCommand.NotifyCanExecuteChanged();
	}
	#endregion

	#region Cursos y divisiones
	private async Task ActualizarCursos()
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

		// La franja de encuadre depende del grado, así que se rearma con cada cambio de curso.
		RecalcularEncuadre();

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
	}
	#endregion

	#region AtrasCommand
	private bool CanExecuteAtrasCommand() =>
		true;

	private void ExecuteAtrasCommand() =>
		Tab = 0;
	#endregion

	#region ContinuarCommand
	private bool CanExecuteContinuarCommand() =>
		!InformacionPersonal.HasErrors && !Domicilio.HasErrors && !Contacto.HasErrors;

	/// <summary>
	/// Paso 1: verifica los datos de la persona y pasa al paso de la inscripción. No guarda nada:
	/// el alta y la inscripción se hacen juntas en el paso 2.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Antes este paso ya daba de alta al alumno y el paso 2 lo inscribía con otra llamada: si la
	/// inscripción fallaba (sin cupo, por ejemplo), el alumno quedaba registrado sin curso.
	/// </para>
	/// <para>
	/// Tres cosas cambiaron. Era <c>async void</c>, así que una excepción fuera del try apagaba
	/// la aplicación en medio de un alta. Si faltaba un campo, reemplazaba los tres ViewModels
	/// del paso por instancias vacías: avisaba de un dato faltante y borraba todos los demás.
	/// Y además el aviso decía "Error al Registrar un Docente" en la pantalla de alumnos.
	/// </para>
	/// <para>
	/// También se fue el "¿Está seguro que desea registrar…?": el botón dice "Continuar" y lo
	/// que hace es seguir; preguntarlo de nuevo no agregaba nada.
	/// </para>
	/// </remarks>
	private async Task ExecuteContinuarCommand()
	{
		if (AvisarDatosPersonalesFaltantes() || !DatosPersonalesValidos())
		{
			return;
		}

		try
		{
			string documento = InformacionPersonal.DocumentoNacionalIdentidad;

			var documentoYaRegistrado = await _servicioAlumnos.ExisteDocumentoAsync(new DocumentoRequest(documento));
			if (documentoYaRegistrado)
			{
				_dialogService.MostrarAdvertencia($"El documento {documento} ya está registrado con otra persona. Revisá el número o buscá el alumno en el índice.", "Documento repetido");

				return;
			}

			Tab = 1;
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo verificar el documento");
		}
	}

	/// <summary>
	/// Avisa qué datos personales faltan y devuelve si faltaba alguno. La usan los dos pasos: el
	/// paso 2 no puede dar por hecho que el 1 sigue completo, porque el usuario puede volver y
	/// borrar un campo.
	/// </summary>
	/// <remarks>
	/// Sexo y Vivienda entran en la guarda aunque salgan de un combo y no de un campo de texto:
	/// arrancan sin selección y al armar el request se les llama .ToString(), así que no
	/// elegirlos no daba el aviso de datos incompletos sino un NullReferenceException.
	/// </remarks>
	private bool AvisarDatosPersonalesFaltantes()
	{
		var faltantes = new List<string>();

		if (string.IsNullOrWhiteSpace(InformacionPersonal.Apellido)) { faltantes.Add("apellido"); }
		if (string.IsNullOrWhiteSpace(InformacionPersonal.Nombre)) { faltantes.Add("nombre"); }
		if (string.IsNullOrWhiteSpace(InformacionPersonal.DocumentoNacionalIdentidad)) { faltantes.Add("documento"); }
		if (string.IsNullOrWhiteSpace(InformacionPersonal.Sexo)) { faltantes.Add("sexo"); }
		if (InformacionPersonal.FechaNacimiento is null) { faltantes.Add("fecha de nacimiento"); }
		if (string.IsNullOrWhiteSpace(Domicilio.Calle)) { faltantes.Add("calle"); }
		if (string.IsNullOrWhiteSpace(Domicilio.Vivienda)) { faltantes.Add("tipo de vivienda"); }
		if (string.IsNullOrWhiteSpace(Domicilio.Localidad)) { faltantes.Add("localidad"); }
		if (string.IsNullOrWhiteSpace(Domicilio.Provincia)) { faltantes.Add("provincia"); }
		if (string.IsNullOrWhiteSpace(Contacto.Telefono)) { faltantes.Add("teléfono"); }
		if (string.IsNullOrWhiteSpace(Contacto.Email)) { faltantes.Add("correo"); }

		if (faltantes.Count == 0)
		{
			return false;
		}

		_dialogService.MostrarAdvertencia($"Falta completar: {string.Join(", ", faltantes)}.", "Datos incompletos");

		return true;
	}

	/// <summary>
	/// Valida el formato de los tres bloques del paso 1 y marca cada campo con su motivo. Sin esto
	/// un documento de siete dígitos o un correo sin arroba pasaban al paso 2 y el error del dominio
	/// aparecía recién al inscribir, lejos del campo que lo causaba.
	/// </summary>
	private bool DatosPersonalesValidos()
	{
		InformacionPersonal.Validar();
		Domicilio.Validar();
		Contacto.Validar();

		var errores = new ObservableValidator[] { InformacionPersonal, Domicilio, Contacto }
			.Sum(bloque => bloque.GetErrors().Count());

		ErroresDelPaso = errores switch
		{
			0 => string.Empty,
			1 => "Hay 1 dato por corregir en este paso: el motivo está debajo del campo marcado.",
			_ => $"Hay {errores} datos por corregir en este paso: el motivo está debajo de cada campo marcado."
		};

		return errores == 0;
	}

	private RegistrarAlumnoRequest ConstruirAltaDeAlumno() =>
		new(Apellido: InformacionPersonal.Apellido,
			Nombre: InformacionPersonal.Nombre,
			DNI: InformacionPersonal.DocumentoNacionalIdentidad,
			Sexo: InformacionPersonal.Sexo.ToString(),
			FechaNacimiento: InformacionPersonal.FechaNacimiento.GetValueOrDefault(),
			Nacionalidad: InformacionPersonal.Nacionalidad,
			Telefono: Contacto.Telefono,
			Email: Contacto.Email,
			Calle: Domicilio.Calle,
			Altura: Domicilio.Altura,
			Vivienda: Domicilio.Vivienda.ToString(),
			Observacion: Domicilio.Observaciones,
			Localidad: Domicilio.Localidad,
			Provincia: Domicilio.Provincia,
			Pais: Domicilio.Pais);
	#endregion

	#region GuardarCommand
	private bool CanExecuteGuardarCommand() =>
		!HasErrors && Curso is not null && Division is not null;

	/// <summary>
	/// Paso 2: da de alta el alumno y lo inscribe en una división, en un solo caso de uso
	/// atómico: si la inscripción falla, el alumno no queda registrado.
	/// </summary>
	/// <remarks>
	/// La confirmación se queda, y es de las pocas que vale la pena: el alumno queda inscripto
	/// en un curso, una división y un ciclo lectivo determinados, y moverlo después es otro
	/// trámite —"Cambiar de división" en la pantalla de cursantes—. El diálogo repite esos tres
	/// datos porque son los que no se pueden corregir con un clic.
	///
	/// Lo que se fue: el "Periodo = string.Empty" que borraba el ciclo lectivo cargado cuando
	/// el aviso era justamente que faltaba el ciclo lectivo.
	/// </remarks>
	private async Task ExecuteGuardarCommandAsync()
	{
		if (Curso is null || Division is null)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(Periodo))
		{
			_dialogService.MostrarAdvertencia("Indicá el ciclo lectivo de la inscripción.", "Falta el ciclo lectivo");

			return;
		}

		if (AvisarDatosPersonalesFaltantes() || !DatosPersonalesValidos())
		{
			Tab = 0;

			return;
		}

		if (!_dialogService.ConfirmarAccion(SolicitudDeDialogo.Revisar(
				titulo: $"Inscribir a {InformacionPersonal.Apellido}, {InformacionPersonal.Nombre}",
				mensaje: $"Curso: {Grados.Decir(Curso.Grado)} ({Curso.NivelEducativo}). "
					   + $"División: {Division.Descripcion}. Ciclo lectivo: {Periodo}. "
					   + "Para moverlo después hay que darlo de baja y cambiarlo de división desde Cursantes.",
				verbo: "Inscribir alumno")))
		{
			return;
		}

		try
		{
			// El formato de los datos, el cupo y la inscripción duplicada los valida Core: acá sólo
			// se muestra la excepción.
			var request = new RegistrarEInscribirAlumnoRequest(ConstruirAltaDeAlumno(), Curso.CursoID, Division.DivisionID, Periodo, FechaInicio);
			var alumnoID = await _servicioAlumnos.RegistrarEInscribirAlumnoAsync(request);

			string inscripto = $"{InformacionPersonal.Apellido}, {InformacionPersonal.Nombre}";
			string destino = $"{Grados.Decir(Curso.Grado)} {Division.Descripcion} ({Periodo})";

			// A la ficha del alumno recién inscripto, no a un formulario vacío: el formulario
			// limpiado conservaba lo elegido en los combos y no confirmaba nada a la vista. El aviso
			// al pie sobrevive a la navegación.
			_legajoStore.PersonaID = alumnoID;
			_legajoStore.Documento = request.Alumno.DNI;

			_dialogService.MostrarInformacion($"{inscripto} quedó inscripto en {destino}.", "Alumno inscripto");
			_perfilNavigationService.Navigate();
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo registrar e inscribir el alumno");
		}
	}
	#endregion
}
