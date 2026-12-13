using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.ServicioAutenticaciones.DTOs.Requests;
using Core.ServicioAutenticaciones;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System;
using WPF_Desktop.Navigation;
using WPF_Desktop.Security;
using WPF_Desktop.Shared;
using WPF_Desktop.ViewModels;

namespace WPF_Desktop.ViewModels.Usuarios;

internal partial class LoginUsuarioViewModel : ObservableValidator
{
	private readonly IServicioAutenticacion _servicioAutenticacion;
	private readonly INavigationService _navigationService;
	private readonly ISesionUsuario _sesion;
	private readonly IDialogService _dialogService;

	[ObservableProperty]
	[NotifyDataErrorInfo]
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe ingresar un correo electrónico.")]
	// Sin expresión regular: el usuario es el email del docente, que valida Persona. La que había
	// acá era más estricta (TLD de 2–4 caracteres, sin "+") y dejaba sin poder ingresar a un docente
	// con un email que el dominio aceptó. Un texto que no es usuario lo rechaza la autenticación.
	private string _usuario = string.Empty;

	[ObservableProperty]
	[NotifyDataErrorInfo]
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe ingresar la clave de acceso para continuar.")]
	private SecureString? _clave;

	/// <summary>
	/// Los mensajes de validación vigentes, en una sola cadena para el aviso del formulario.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Era una <c>[ObservableProperty]</c> que NADIE asignaba nunca: arrancaba en
	/// <see cref="string.Empty"/> y se quedaba ahí, porque los errores salían por
	/// <c>MessageBox</c>. La vista, en cambio, enlaza la visibilidad del aviso contra
	/// <c>HasErrors</c>, que sí se enciende solo —lo pone <see cref="ObservableValidator"/>
	/// cuando falla un atributo de validación—. Resultado: aparecía el recuadro vacío, porque
	/// el texto y la visibilidad del mismo aviso venían de dos fuentes sin relación.
	/// </para>
	/// <para>
	/// Ahora las dos leen lo mismo. Se calcula en lugar de guardarse para que no haya un
	/// segundo estado que pueda quedar desfasado de los errores reales.
	/// </para>
	/// </remarks>
	public string MensajeError =>
		string.Join(Environment.NewLine, GetErrors().Select(error => error.ErrorMessage));

	#region Commands
	public IAsyncRelayCommand RegistrarCommandAsync { get; }
	#endregion


	public LoginUsuarioViewModel(INavigationService<MainViewModel> navigationService,
								 IServicioAutenticacion servicioAutenticacion,
								 IDialogService dialogService,
								 ISesionUsuario sesion)
	{
		_servicioAutenticacion = servicioAutenticacion;
		_navigationService = navigationService;
		_dialogService = dialogService;
		_sesion = sesion;

		RegistrarCommandAsync = new AsyncRelayCommand<string>(ExecuteRegistrarCommand, CanExecuteRegistrarCommand);

		// MensajeError se deriva de los errores, así que se avisa cuando ellos cambian.
		// CanExecuteRegistrarCommand lee HasErrors: sin este aviso el comando nunca se reevalúa.
		ErrorsChanged += (_, _) =>
		{
			OnPropertyChanged(nameof(MensajeError));
			RegistrarCommandAsync.NotifyCanExecuteChanged();
		};
	}

	/*
	public string Usuario
	{
		get
		{
			return _usuario;
		}

		set
		{
			_errorsByProperty.Remove(nameof(Usuario));
			_usuario = value;
			OnPropertyChanged(nameof(Usuario));

			if (string.IsNullOrWhiteSpace(value))
			{
				_errorsByProperty.Add(nameof(Usuario),
					new List<string>
					{
						"Se debe ingresar un correo electrónico."
					});
				ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Usuario)));
			}
			else
			{
				if (!Regex.IsMatch(Usuario, @"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(2500)))
				{
					_errorsByProperty.Add(nameof(Usuario),
						new List<string>
						{
							"Correo electrónico inválido."
						});
					ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Usuario)));
				}
			}
		}
	}

	public SecureString Clave
	{
		get
		{
			return _clave;
		}

		set
		{
			_clave = value;
			OnPropertyChanged(nameof(Clave));
		}
	}
	*/

	#region DataError
	/*
	public IEnumerable GetErrors(string? propertyName) =>
		_errorsByProperty.GetValueOrDefault(propertyName, new List<string>());

	public bool HasErrors =>
		_errorsByProperty.Any();
	*/
	#endregion

	#region RegistrarCommand
	private bool CanExecuteRegistrarCommand(object? obj) =>
		!HasErrors;

	private async Task ExecuteRegistrarCommand(object? obj)
	{
		switch (obj)
		{
			case "Login":
				if (string.IsNullOrWhiteSpace(Usuario) || Clave is null)
				{
					// Sin MessageBox y sin borrar el usuario: el aviso de esta pantalla vive
					// pegado al formulario, y vaciar el campo de usuario cuando lo que faltaba
					// era la contraseña obligaba a escribirlo de nuevo.
					_dialogService.MostrarAdvertencia("Completá el usuario y la contraseña para entrar.", "Faltan datos");

					return;
				}

				try
				{
					Clave.MakeReadOnly();

					var request = new LoginRequest(Usuario, Clave);
					var response = await _servicioAutenticacion.Login(request);


					// La sesión va al singleton, no a Thread.CurrentPrincipal: en .NET (Core) el
					// security context no viaja con el ExecutionContext, así que el principal no
					// llega a las continuaciones async que retomen fuera del hilo de UI, y la
					// autorización del RBAC no puede depender de eso (ver SesionUsuario).
					_sesion.Iniciar(response.UsuarioID, response.RolesIDs);

					// Sin mensaje de "usuario logueado": el único receptor era MainViewModel, que se
					// construye DESPUÉS del login y nunca lo recibía. Quien necesita al usuario lo
					// lee de la sesión.
					Application.Current.MainWindow.Close();
				}
				catch (Exception ex)
				{
					_dialogService.MostrarError(ex.Message, "No se pudo entrar");
				}

				break;

		}
	}
	#endregion
}