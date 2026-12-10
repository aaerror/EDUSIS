using Domain.Personas.Domicilios;
using Domain.Personas.Exceptions;
using Domain.Shared;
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

	private Persona(Guid personaId)
		: base(personaId) { }

	private Persona(Guid personaId, DatosPersonales datosPersonales, Domicilio unDomicilio, string email, string telefono)
		: this(personaId)
	{
		Id = personaId;
		DatosPersonales = datosPersonales;
		Domicilio = unDomicilio;
		RegistrarEmail(email);
		RegistrarTelefono(telefono);
	}

	public Persona(DatosPersonales datosPersonales, Domicilio unDomicilio, string email, string telefono)
		: this(Guid.NewGuid(), datosPersonales, unDomicilio, email, telefono)
	{
		if (datosPersonales is null)
		{
			throw new ArgumentNullException(nameof(datosPersonales), "Datos personales inexistentes.");
		}

		if (unDomicilio is null)
		{
			throw new ArgumentNullException(nameof(unDomicilio), "Domicilio inexistentes.");
		}

		if (string.IsNullOrWhiteSpace(email))
		{
			throw new EmailRequeridoException();
		}

		if (string.IsNullOrWhiteSpace(telefono))
		{
			throw new TelefonoRequeridoException();
		}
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
	private bool EsEmailValido(string unEmail)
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

	private void RegistrarEmail(string unEmail)
	{
		if (!EsEmailValido(unEmail))
		{
			throw new FormatoEmailInvalidoException();
		}

		Email = unEmail;
	}

	public void CambiarEmail(string unEmail) => RegistrarEmail(unEmail);

	private bool EsTelefonoValido(string unTelefono)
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
		if (re.IsMatch(unTelefono))
		{
			esValido = true;
		}

		return esValido;
	}

	private void RegistrarTelefono(string unTelefono)
	{
		var normalizado = NormalizarTelefono(unTelefono);

		if (!EsTelefonoValido(normalizado))
		{
			throw new FormatoTelefonoInvalidoException();
		}

		Telefono = normalizado;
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