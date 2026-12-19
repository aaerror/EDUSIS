using Domain.Personas;
using Domain.Personas.Domicilios;
using Domain.Personas.Exceptions;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Personas;

/// <summary>
/// Base <see cref="Persona"/> (abstracta): camino válido del constructor, mutaciones de nombre,
/// sexo, domicilio y contacto, e invariantes. <c>FormatoEmailInvalidoException</c> y
/// <c>FormatoTelefonoInvalidoException</c> son <c>internal</c>: se verifican por el nombre del
/// tipo. Se usa una <see cref="Persona"/> de prueba definida en este archivo.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class PersonaTests
{
	private static PersonaDePrueba CrearPersona() =>
		new(
			new DatosPersonalesBuilder().Build(),
			new DomicilioBuilder().Build(),
			"maria.gonzalez@correo.com",
			"3814123456");

	#region Camino válido
	[Fact]
	public void El_constructor_asigna_datos_personales_domicilio_email_y_telefono()
	{
		var datos = new DatosPersonalesBuilder().ConApellidoYNombre("Ñáñez", "José María").Build();
		var domicilio = new DomicilioBuilder().Build();

		var persona = new PersonaDePrueba(datos, domicilio, "maria.gonzalez@correo.com", "3814123456");

		persona.DatosPersonales.ShouldBe(datos);
		persona.Domicilio.ShouldBe(domicilio);
		persona.Email.ShouldBe("maria.gonzalez@correo.com");
		persona.Telefono.ShouldBe("3814123456");
		persona.Id.ShouldNotBe(Guid.Empty);
	}

	[Fact]
	public void CambiarNombreCompleto_actualiza_los_datos_personales()
	{
		var persona = CrearPersona();

		persona.CambiarNombreCompleto("Gómez", "Lucía");

		persona.DatosPersonales.NombreCompleto().ShouldBe("Gómez, Lucía");
	}

	[Fact]
	public void CambiarSexo_actualiza_el_sexo_registrado()
	{
		var persona = CrearPersona();

		persona.CambiarSexo("Ñáñez", "José", nameof(Sexo.Masculino));

		persona.DatosPersonales.Sexo.ShouldBe(Sexo.Masculino);
	}

	[Fact]
	public void CambiarDomicilio_reemplaza_el_domicilio()
	{
		var persona = CrearPersona();
		var nuevo = new DomicilioBuilder().ConLocalidad("Tafí Viejo").Build();

		persona.CambiarDomicilio(nuevo);

		persona.Domicilio.ShouldBe(nuevo);
	}

	[Fact]
	public void CambiarDireccion_reemplaza_la_direccion_y_conserva_la_ubicacion()
	{
		var persona = CrearPersona();
		var ubicacionOriginal = persona.Domicilio.Ubicacion;
		var nuevaDireccion = Direccion.Crear("Avenida Perón", "999", nameof(Vivienda.Departamento), string.Empty);

		persona.CambiarDireccion(nuevaDireccion);

		persona.Domicilio.Direccion.Calle.ShouldBe("Avenida Perón");
		persona.Domicilio.Ubicacion.ShouldBe(ubicacionOriginal);
	}

	[Fact]
	public void CambiarEmail_actualiza_el_email_con_un_valor_valido()
	{
		var persona = CrearPersona();

		persona.CambiarEmail("nuevo.correo@dominio.org");

		persona.Email.ShouldBe("nuevo.correo@dominio.org");
	}

	[Fact]
	public void CambiarTelefono_actualiza_el_telefono_con_un_valor_valido()
	{
		var persona = CrearPersona();

		persona.CambiarTelefono("3814999888");

		persona.Telefono.ShouldBe("3814999888");
	}

	/// <remarks>
	/// El formulario muestra "11 5555 5555" de ejemplo y su validación admite separadores; el dominio
	/// rechazaba cualquier espacio y el alta fallaba recién al confirmar el segundo paso.
	/// </remarks>
	[Theory]
	[InlineData("351 555 1234", "3515551234")]
	[InlineData("11 5555-5555", "1155555555")]
	[InlineData("0351-4123456", "03514123456")]
	[InlineData("0351 15 5551234", "0351155551234")]
	public void CambiarTelefono_admite_espacios_y_guiones_y_guarda_solo_los_digitos(string escrito, string guardado)
	{
		var persona = CrearPersona();

		persona.CambiarTelefono(escrito);

		persona.Telefono.ShouldBe(guardado);
	}
	#endregion

	#region Invariantes
	[Fact]
	public void CambiarSexo_al_mismo_sexo_registrado_lanza_SexoSinCambiosException()
	{
		var persona = CrearPersona();

		Should.Throw<SexoSinCambiosException>(() => persona.CambiarSexo("Ñáñez", "José", nameof(Sexo.Femenino)));
	}

	[Fact]
	public void CambiarDomicilio_con_null_lanza_ArgumentNullException()
	{
		var persona = CrearPersona();

		Should.Throw<ArgumentNullException>(() => persona.CambiarDomicilio(null!));
	}

	[Fact]
	public void El_constructor_con_datos_personales_null_lanza_ArgumentNullException()
	{
		Should.Throw<ArgumentNullException>(() =>
			new PersonaDePrueba(null!, new DomicilioBuilder().Build(), "maria.gonzalez@correo.com", "3814123456"));
	}

	[Fact]
	public void El_constructor_con_domicilio_null_lanza_ArgumentNullException()
	{
		Should.Throw<ArgumentNullException>(() =>
			new PersonaDePrueba(new DatosPersonalesBuilder().Build(), null!, "maria.gonzalez@correo.com", "3814123456"));
	}

	/// <remarks>
	/// Regresión: un email <see langword="null"/> llegaba a <c>Regex.IsMatch</c> y salía la
	/// <see cref="ArgumentNullException"/> del BCL, con su mensaje en inglés, y uno vacío daba
	/// "formato inválido": la guarda de "requerido" nunca se alcanzaba.
	/// </remarks>
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void El_constructor_sin_email_lanza_EmailRequeridoException(string? email)
	{
		var ex = Should.Throw<Exception>(() =>
			new PersonaDePrueba(new DatosPersonalesBuilder().Build(), new DomicilioBuilder().Build(), email!, "3814123456"));

		ex.GetType().Name.ShouldBe("EmailRequeridoException");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void El_constructor_sin_telefono_lanza_TelefonoRequeridoException(string? telefono)
	{
		var ex = Should.Throw<Exception>(() =>
			new PersonaDePrueba(new DatosPersonalesBuilder().Build(), new DomicilioBuilder().Build(), "maria.gonzalez@correo.com", telefono!));

		ex.GetType().Name.ShouldBe("TelefonoRequeridoException");
	}

	[Fact]
	public void CambiarEmail_sin_email_lanza_EmailRequeridoException()
	{
		var persona = new PersonaDePrueba(new DatosPersonalesBuilder().Build(), new DomicilioBuilder().Build(), "maria.gonzalez@correo.com", "3814123456");

		var ex = Should.Throw<Exception>(() => persona.CambiarEmail(null!));

		ex.GetType().Name.ShouldBe("EmailRequeridoException");
		persona.Email.ShouldBe("maria.gonzalez@correo.com");
	}

	[Theory]
	[InlineData("sin-arroba")]
	[InlineData("mal@dominio.")]
	[InlineData("mal@dominio")]
	[InlineData("con espacio@dominio.com")]
	[InlineData("mal@dominio.c0m")]
	public void El_constructor_con_email_de_formato_invalido_lanza_FormatoEmailInvalidoException(string email)
	{
		var ex = Should.Throw<Exception>(() =>
			new PersonaDePrueba(new DatosPersonalesBuilder().Build(), new DomicilioBuilder().Build(), email, "3814123456"));

		ex.GetType().Name.ShouldBe("FormatoEmailInvalidoException");
	}

	/// <remarks>
	/// La regla anterior fijaba los TLD (.com, .net, .org, .gov) y rechazaba los dominios
	/// argentinos, incluido el .edu.ar de las escuelas.
	/// </remarks>
	[Theory]
	[InlineData("preceptoria@escuela.edu.ar")]
	[InlineData("docente@correo.com.ar")]
	[InlineData("docente@dominio.xyz")]
	[InlineData("nombre+x@escuela.edu.ar")]
	[InlineData("docente@escuela.academy")]
	public void El_constructor_acepta_emails_con_cualquier_TLD_alfabetico(string email)
	{
		var persona = new PersonaDePrueba(new DatosPersonalesBuilder().Build(), new DomicilioBuilder().Build(), email, "3814123456");

		persona.Email.ShouldBe(email);
	}

	[Theory]
	[InlineData("12345")]
	[InlineData("no-es-un-numero")]
	[InlineData("00000000")]
	public void El_constructor_con_telefono_de_formato_invalido_lanza_FormatoTelefonoInvalidoException(string telefono)
	{
		var ex = Should.Throw<Exception>(() =>
			new PersonaDePrueba(new DatosPersonalesBuilder().Build(), new DomicilioBuilder().Build(), "maria.gonzalez@correo.com", telefono));

		ex.GetType().Name.ShouldBe("FormatoTelefonoInvalidoException");
	}

	[Fact]
	public void CambiarEmail_con_formato_invalido_lanza_FormatoEmailInvalidoException()
	{
		var persona = CrearPersona();

		var ex = Should.Throw<Exception>(() => persona.CambiarEmail("mal"));

		ex.GetType().Name.ShouldBe("FormatoEmailInvalidoException");
	}

	[Fact]
	public void CambiarEmail_con_formato_invalido_no_modifica_el_email_actual()
	{
		var persona = CrearPersona();

		Should.Throw<Exception>(() => persona.CambiarEmail("mal"));

		persona.Email.ShouldBe("maria.gonzalez@correo.com");
	}

	/// <remarks>Regresión: el correo cambiaba antes de rechazar el teléfono y se guardaba después.</remarks>
	[Fact]
	public void CambiarContacto_con_un_dato_invalido_no_cambia_ninguno()
	{
		var persona = CrearPersona();
		var (email, telefono) = (persona.Email, persona.Telefono);

		Should.Throw<FormatoTelefonoInvalidoException>(() => persona.CambiarContacto("nuevo.correo@dominio.org", "12345"));
		Should.Throw<FormatoEmailInvalidoException>(() => persona.CambiarContacto("mal", "3814999888"));

		persona.Email.ShouldBe(email);
		persona.Telefono.ShouldBe(telefono);
	}

	[Fact]
	public void CambiarTelefono_con_formato_invalido_lanza_FormatoTelefonoInvalidoException()
	{
		var persona = CrearPersona();

		var ex = Should.Throw<Exception>(() => persona.CambiarTelefono("12345"));

		ex.GetType().Name.ShouldBe("FormatoTelefonoInvalidoException");
	}
	#endregion
}

#region Doble de prueba
internal sealed class PersonaDePrueba : Persona
{
	public PersonaDePrueba(DatosPersonales datosPersonales, Domicilio domicilio, string email, string telefono)
		: base(datosPersonales, domicilio, email, telefono)
	{
	}
}
#endregion
