using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.ServicioDocentes;
using Core.Shared.DTOs.Personas.Requests;
using Core.Shared.Seguridad;
using Domain.Usuarios;
using WPF_Desktop.Security;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using WPF_Desktop.Navigation;
using WPF_Desktop.Shared;
using WPF_Desktop.Store;
using WPF_Desktop.ViewModels.Shared.Messages;

namespace WPF_Desktop.ViewModels.Docentes;

/// <summary>Los bloques editables del perfil docente. Se edita uno por vez.</summary>
internal enum BloqueDelPerfil
{
	Identificacion,
	DatosPersonales,
	Contacto,
	Domicilio
}

internal partial class PerfilDocenteViewModel : ObservableObject, IUbicacion
{
	#region Servicio
	private readonly IServicioDocente _servicioDocentes;
	private readonly IDialogService _dialogService;
	#endregion

	private LegajoStore _perfilBuscadoStore;

	/// <summary>El docente del perfil, tomado del store una vez validado en el constructor.</summary>
	private readonly Guid _docenteID;

	/// <summary>
	/// Ruta hasta acá. Esta pantalla era una de las siete sin ninguna salida: se entraba desde
	/// el índice de docentes y el único camino de vuelta era elegir otra sección en el rail.
	/// </summary>
	public IReadOnlyList<Migaja> Ruta { get; }

	#region Response
	private PerfilDocenteResponse? _docenteTemporal;

	[ObservableProperty]
	private PerfilDocenteResponse? _docente;
	#endregion

	/// <summary>
	/// Puestos, licencias en curso, carga horaria y cuenta, en sólo lectura (UI-72). <c>null</c>
	/// mientras no cargó o si la consulta falló: el resto del perfil sigue usable.
	/// </summary>
	/// <remarks>
	/// Da también el legajo de la cabecera: el de <see cref="Docente"/> está atado al campo editable
	/// de Identificación y la cabecera cambiaría mientras se lo tipea.
	/// </remarks>
	[ObservableProperty]
	private SituacionLaboralViewModel? _situacionLaboral;

	#region Request
	private CambiarSexoRequest? _cambiarSexoRequest;
	private CambiarContactoRequest? _cambiarContactoRequest;
	private CambiarDomicilioRequest? _cambiarDomicilioRequest;
	#endregion

	/// <summary>
	/// El bloque con la edición abierta, o ninguno. Reemplaza a cuatro banderas que podían quedar
	/// varias en true a la vez y a los switch por texto que las leían: un nombre mal escrito en la
	/// vista dejaba el botón deshabilitado sin error. La vista pasa el bloque con x:Static.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(EditandoIdentificacion))]
	[NotifyPropertyChangedFor(nameof(EditandoDatosPersonales))]
	[NotifyPropertyChangedFor(nameof(EditandoContacto))]
	[NotifyPropertyChangedFor(nameof(EditandoDomicilio))]
	[NotifyCanExecuteChangedFor(nameof(EditarCommand))]
	[NotifyCanExecuteChangedFor(nameof(CancelarCommand))]
	[NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
	private BloqueDelPerfil? _bloqueAbierto;

	public bool EditandoIdentificacion => BloqueAbierto == BloqueDelPerfil.Identificacion;
	public bool EditandoDatosPersonales => BloqueAbierto == BloqueDelPerfil.DatosPersonales;
	public bool EditandoContacto => BloqueAbierto == BloqueDelPerfil.Contacto;
	public bool EditandoDomicilio => BloqueAbierto == BloqueDelPerfil.Domicilio;

	#region Commands
	public IAsyncRelayCommand CargarPerfilCommandAsync { get; }
	public IAsyncRelayCommand CancelarCommand { get; }
	public IRelayCommand EditarCommand { get; }
	public IAsyncRelayCommand GuardarCommand { get; }
	public IRelayCommand VolverCommand { get; }
	#endregion


	public PerfilDocenteViewModel(IServicioDocente servicioDocentes,
								  IDialogService dialogService,
								  INavigationService<GestionDocentesViewModel> gestionDocentesNavigationService,
								  LegajoStore perfilBuscadoStore,
								  ISesionActual sesion,
								  FichaDocenteViewModel ficha)
	{
		Ficha = ficha;
		Ficha.Seccion = FichaDocenteViewModel.PERFIL;

		_servicioDocentes = servicioDocentes;
		_dialogService = dialogService;
		_perfilBuscadoStore = perfilBuscadoStore;

		// La guarda cubre las dos propiedades del store porque se escriben juntas. Con
		// PersonaID tipado como Guid no nulable, "nadie buscó un docente" llegaba como Guid.Empty y
		// el request salía igual hacia Core, que lo rechazaba sin que la pantalla explicara nada.
		if (_perfilBuscadoStore.PersonaID is null || string.IsNullOrWhiteSpace(_perfilBuscadoStore.Documento))
		{
			throw new ArgumentNullException(nameof(perfilBuscadoStore), "Error al ver el perfil del docente. Primero debe buscar un docente antes de continuar.");
		}

		_docenteID = _perfilBuscadoStore.PersonaID.Value;

		CargarPerfilCommandAsync = new AsyncRelayCommand(CargarPerfilCommandAsyncExecute);
		VolverCommand = new RelayCommand(gestionDocentesNavigationService.Navigate);

		Ruta = new[]
		{
			Migaja.Hacia("DOCENTES", VolverCommand),
			Migaja.Actual("PERFIL")
		};

		// Los tres casos de uso de guardado exigen GestionarDocentes en Core. Sin la guarda acá, quien
		// entra al perfil sólo para consultar abría el bloque, editaba y recién al guardar se enteraba.
		EditarCommand = new RelayCommand<BloqueDelPerfil>(bloque => BloqueAbierto = bloque, sesion.Permite<BloqueDelPerfil>(Permiso.GestionarDocentes, _ => BloqueAbierto is null));
		CancelarCommand = new AsyncRelayCommand<BloqueDelPerfil>(CancelarCommandExecute, bloque => BloqueAbierto == bloque);
		GuardarCommand = new AsyncRelayCommand<BloqueDelPerfil>(GuardarCommandExecute, sesion.Permite<BloqueDelPerfil>(Permiso.GestionarDocentes, bloque => BloqueAbierto == bloque));
	}

	/// <summary>Cabecera común con Puestos y Licencias: a quién pertenece la pantalla y el salto entre las tres.</summary>
	public FichaDocenteViewModel Ficha { get; }

	// La ficha primero y no en paralelo: comparte el DbContext de la pantalla.
	public async Task CargarPerfilCommandAsyncExecute()
	{
		await Ficha.CargarCommandAsync.ExecuteAsync(null);
		await IntentarCargarPerfilAsync();
	}

	/// <summary>
	/// Carga el perfil desde Core y avisa si falla. Devuelve si pudo cargarlo.
	/// </summary>
	/// <remarks>
	/// Sin el try, una falla de la base al entrar o al cancelar subía al manejador global. Cancelar
	/// usa el resultado: si la recarga falla, el bloque queda abierto, porque cerrarlo mostraría
	/// como guardado lo que se tipeó y no se guardó.
	/// </remarks>
	private async Task<bool> IntentarCargarPerfilAsync()
	{
		try
		{
			var request = new DocenteIDRequest(_docenteID);
			_docenteTemporal = await _servicioDocentes.VerPerfilDocenteAsync(request);
			Docente = _docenteTemporal;
		}
		catch (Exception ex)
		{
			_dialogService.MostrarError(ex.Message, "No se pudo cargar el perfil del docente");
			return false;
		}

		await CargarSituacionLaboralAsync();
		return true;
	}

	/// <remarks>
	/// Aparte del perfil: si falla, se avisa con su propio título y el perfil queda editable. Se
	/// recarga junto con él, así una corrección de legajo se ve también en la cabecera.
	/// </remarks>
	private async Task CargarSituacionLaboralAsync()
	{
		try
		{
			var resumen = await _servicioDocentes.VerResumenDocenteAsync(new DocenteIDRequest(_docenteID));
			SituacionLaboral = resumen is null ? null : new SituacionLaboralViewModel(resumen);
		}
		catch (Exception ex)
		{
			SituacionLaboral = null;
			_dialogService.MostrarError(ex.Message, "No se pudo cargar la situación laboral del docente");
		}
	}

	#region EditarCommand y CancelarCommand
	/*
		Se abre un bloque por vez. Cancelar recarga el perfil entero desde Core: con dos bloques
		abiertos, cancelar uno descartaba en silencio lo tipeado en el otro. BloqueAbierto notifica a
		los tres comandos, así que el "Editar" de los demás bloques se apaga apenas se abre uno.
	*/
	private async Task CancelarCommandExecute(BloqueDelPerfil bloque)
	{
		// Si la recarga falla el bloque queda abierto: cerrarlo mostraría como guardado lo que se
		// tipeó y no se guardó.
		if (await IntentarCargarPerfilAsync())
		{
			BloqueAbierto = null;
		}
	}
	#endregion

	#region GuardarCommand
	/// <summary>
	/// Guarda el bloque que se estaba editando.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Ya no pregunta "¿Desea continuar?". Cada bloque se abre con "Editar", se modifica a la
	/// vista y se cierra con "Guardar cambios" o con "Cancelar": pedir confirmación encima de
	/// eso era un cuarto paso que repetía en un cartel los datos que el usuario tiene delante.
	/// La confirmación se reserva para lo que no se puede deshacer; esto se vuelve a editar.
	/// </para>
	/// <para>
	/// Lo que sí faltaba es la respuesta: antes el éxito salía con "¡Datos actualizados
	/// correctamente!" en un MessageBox y había que despacharlo. Ahora el aviso al pie nombra
	/// el bloque, así que se sabe cuál de los tres se guardó.
	/// </para>
	/// </remarks>
	private async Task GuardarCommandExecute(BloqueDelPerfil bloque)
	{
		// Sin perfil cargado no hay bloque abierto, y GuardarCommand no se ofrece.
		if (Docente is not { } docente)
		{
			return;
		}

		switch (bloque)
		{
			case BloqueDelPerfil.Contacto:
				try
				{
					_cambiarContactoRequest = new CambiarContactoRequest(docente.DocenteID,
																		 docente.ContactoDTO.Telefono,
																		 docente.ContactoDTO.Email);
					await _servicioDocentes.ActualizarContacto(_cambiarContactoRequest);

					BloqueAbierto = null;
					_dialogService.MostrarInformacion($"Teléfono {docente.ContactoDTO.Telefono} y correo {docente.ContactoDTO.Email}.", "Contacto guardado");
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo guardar el contacto");
				}
				break;

			case BloqueDelPerfil.Domicilio:
				try
				{
					_cambiarDomicilioRequest = new CambiarDomicilioRequest(docente.DocenteID,
																		   docente.DomicilioDTO.Calle,
																		   docente.DomicilioDTO.Altura,
																		   docente.DomicilioDTO.Vivienda,
																		   docente.DomicilioDTO.Observacion,
																		   docente.DomicilioDTO.Localidad,
																		   docente.DomicilioDTO.Provincia,
																		   docente.DomicilioDTO.Pais);
					await _servicioDocentes.ActualizarDomicilio(_cambiarDomicilioRequest);

					BloqueAbierto = null;
					_dialogService.MostrarInformacion($"{docente.DomicilioDTO.Calle} {docente.DomicilioDTO.Altura}, {docente.DomicilioDTO.Localidad}.", "Domicilio guardado");
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo guardar el domicilio");
				}
				break;

			case BloqueDelPerfil.DatosPersonales:
				try
				{
					_cambiarSexoRequest = new CambiarSexoRequest(docente.DocenteID,
																 docente.InformacionPersonalDTO.Apellido,
																 docente.InformacionPersonalDTO.Nombre,
																 docente.InformacionPersonalDTO.Sexo);
					await _servicioDocentes.ActualizarSexo(_cambiarSexoRequest);

					BloqueAbierto = null;
					_dialogService.MostrarInformacion($"{docente.InformacionPersonalDTO.Apellido}, {docente.InformacionPersonalDTO.Nombre}.", "Datos personales guardados");
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo guardar los datos personales");
				}
				break;

			case BloqueDelPerfil.Identificacion:
				try
				{
					// Legajo, CUIL y documento van juntos: el cuerpo del CUIL es el documento.
					await _servicioDocentes.CorregirIdentificacionDocenteAsync(new CorregirIdentificacionDocenteRequest(
						DocenteID: docente.DocenteID,
						Legajo: docente.Legajo,
						CUIL: docente.CUIL,
						Documento: docente.InformacionPersonalDTO.DNI));

					BloqueAbierto = null;
					_dialogService.MostrarInformacion($"Legajo {docente.Legajo}, CUIL {docente.CUIL} y DNI {docente.InformacionPersonalDTO.DNI}.", "Identificación guardada");
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo guardar la identificación");
				}
				break;
		}
	}
	#endregion
}