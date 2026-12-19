using Domain.Personas.Domicilios;
using Domain.Personas.Exceptions;
using Domain.Shared;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Domain.Personas;

public abstract class Persona : Entity
{
	public DatosPersonales DatosPersonales { get; private set; }
	public Domicilio Domicilio { get; private set; }
	public string Email { get; private set; }
	public string Telefono { get; private set; }


	#region CONSTRUCTOR
	protected Persona()
		: base() { }

	/// <remarks>
	/// Valida antes de asignar. Antes las guardas estaban en el cuerpo de un constructor que
	/// encadenaba con otro que ya asignaba y registraba el contacto: un email <see langword="null"/>
	/// llegaba a <c>Regex.IsMatch</c> y salía la excepción del BCL, en inglés, y las guardas de
	/// "requerido" nunca se alcanzaban.
	/// </remarks>
	public Persona(DatosPersonales datosPersonales, Domicilio unDomicilio, string email, string telefono)
		: base(Guid.NewGuid())
	{
		if (datosPersonales is null)
		{
			throw new ArgumentNullException(nameof(datosPersonales), "Datos personales inexistentes.");
		}

		if (unDomicilio is null)
		{
			throw new ArgumentNullException(nameof(unDomicilio), "Domicilio inexistente.");
		}

		DatosPersonales = datosPersonales;
		Domicilio = unDomicilio;
		RegistrarEmail(email);
		RegistrarTelefono(telefono);
	}
	#endregion

	#region InformacionPersonal
	public void CambiarNombreCompleto(string apellido, string nombre)
	{
		DatosPersonales = DatosPersonales.CambiarNombreCompleto(apellido, nombre);
	}

	public void CambiarSexo(string apellido, string nombre, string sexo)
	{
		DatosPersonales = DatosPersonales.CambiarSexo(apellido, nombre, sexo);
	}

	/// <inheritdoc cref="DatosPersonales.CorregirNombreYSexo"/>
	public void CorregirNombreYSexo(string apellido, string nombre, string sexo)
	{
		DatosPersonales = DatosPersonales.CorregirNombreYSexo(apellido, nombre, sexo);
	}

	/// <summary>
	/// Corrige el documento. Es <c>protected</c>: cada tipo de persona decide qué más arrastra el
	/// cambio (el docente, su CUIL).
	/// </summary>
	protected void CorregirDocumento(string documento)
	{
		DatosPersonales = DatosPersonales.CorregirDocumento(documento);
	}
	#endregion

	#region Domicilio
	public void CambiarDomicilio(Domicilio unDomicilio)
	{
		if (unDomicilio is null)
		{
			throw new ArgumentNullException(nameof(unDomicilio), "Datos del nuevo domicilio incompletos.");
		}

		Domicilio = unDomicilio;
	}

	public void CambiarDireccion(Direccion nuevaDireccion)
	{
		Domicilio = Domicilio.CambiarDireccion(nuevaDireccion);
	}
	#endregion

	#region Contacto
	/// <summary>
	/// Cambia correo y teléfono juntos: si uno de los dos es inválido no cambia ninguno. Con los dos
	/// cambios por separado, un teléfono rechazado dejaba el correo nuevo en la entidad, y el
	/// siguiente guardado de la pantalla lo persistía.
	/// </summary>
	public void CambiarContacto(string unEmail, string unTelefono)
	{
		ValidarEmail(unEmail);
		RegistrarTelefono(unTelefono);
		RegistrarEmail(unEmail);
	}

	/// <summary>Si el correo tiene el formato que admite una persona.</summary>
	public static bool EsEmailValido(string unEmail)
	{
		bool esValido = false;

		/**
		 * Usamos regular expression para validar el formato del email.
		 * https://mailtrap.io/blog/validate-email-address-c/
		 */
		// Antes sólo admitía .com, .net, .org y .gov: rechazaba .ar y .edu.ar, los dominios más
		// comunes de una escuela argentina. Ahora pide dominio con al menos un punto y un TLD
		// alfabético de dos o más letras, sin fijar cuáles.
		Regex re = new Regex(@"^[^@\s]+@(?:[^@\s.]+\.)+[A-Za-z]{2,}$");
		if (re.IsMatch(unEmail))
		{
			esValido = true;
		}

		return esValido;
	}

	private static void ValidarEmail(string unEmail)
	{
		if (string.IsNullOrWhiteSpace(unEmail))
		{
			throw new EmailRequeridoException();
		}

		if (!EsEmailValido(unEmail))
		{
			throw new FormatoEmailInvalidoException();
		}
	}

	[MemberNotNull(nameof(Email))]
	private void RegistrarEmail(string unEmail)
	{
		ValidarEmail(unEmail);

		Email = unEmail;
	}

	public void CambiarEmail(string unEmail) => RegistrarEmail(unEmail);

	/// <summary>Si el teléfono, sin sus separadores, tiene el formato que admite una persona.</summary>
	public static bool EsTelefonoValido(string unTelefono)
	{
		bool esValido = false;

		/**
		 * Usamos regular expression para validar el formato del número de teléfono
		 * 
		 * https://es.stackoverflow.com/questions/136325/validar-tel%C3%A9fonos-de-argentina-con-una-expresi%C3%B3n-regular
		 * 
		 * Toma como opcionales:
		 *      el prefijo internacional (54)
		 *      el prefijo internacional para celulares (9)
		 *      el prefijo de acceso a interurbanas (0)
		 *      el prefijo local para celulares (15)
		 * Es obligatorio:
		 *       el código de área (11, 2xx, 2xxx, 3xx, 3xxx, 6xx y 8xx)
		 *       (no toma como válido un número local sin código de área como 4444-0000)
		 **/
		Regex re = new Regex(@"^(?:(?:00)?549?)?0?(?:11|[2368]\d)(?:(?=\d{0,2}15)\d{2})??\d{8}$");
		if (re.IsMatch(NormalizarTelefono(unTelefono)))
		{
			esValido = true;
		}

		return esValido;
	}

	[MemberNotNull(nameof(Telefono))]
	private void RegistrarTelefono(string unTelefono)
	{
		if (string.IsNullOrWhiteSpace(unTelefono))
		{
			throw new TelefonoRequeridoException();
		}

		if (!EsTelefonoValido(unTelefono))
		{
			throw new FormatoTelefonoInvalidoException();
		}

		Telefono = NormalizarTelefono(unTelefono);
	}

	/// <summary>
	/// Quita los separadores habituales (espacio, guion, punto) y deja sólo los dígitos que valida la
	/// expresión. Sin esto "351 555 1234" —el formato que el formulario muestra de ejemplo— se
	/// rechazaba al confirmar el alta.
	/// </summary>
	private static string NormalizarTelefono(string unTelefono) =>
		Regex.Replace(unTelefono, @"[\s\.-]", string.Empty);

	public void CambiarTelefono(string unTelefono) => RegistrarTelefono(unTelefono);
	#endregion
}