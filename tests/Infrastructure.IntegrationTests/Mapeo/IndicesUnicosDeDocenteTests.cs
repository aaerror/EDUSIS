using Core.ServicioDocentes.Exceptions;
using Core.Shared.Personas.Exceptions;
using EDUSIS.TestSupport.Builders;
using EDUSIS.TestSupport.Infraestructura;
using Infrastructure.IntegrationTests.Infraestructura;
using Shouldly;
using Xunit;

namespace Infrastructure.IntegrationTests.Mapeo;

/// <summary>
/// Índices únicos de legajo y CUIL del docente, y su traducción en <see cref="UnitOfWork"/>. Es la
/// carrera que la consulta previa de Core no cubre: dos altas que pasan el Existe* a la vez. Antes la
/// unicidad era sólo esa consulta y la segunda alta quedaba guardada.
/// </summary>
public sealed class IndicesUnicosDeDocenteTests : BaseIntegracion
{
	public IndicesUnicosDeDocenteTests(SqlServerFixture fixture)
		: base(fixture)
	{
	}

	// El CUIL lo deriva el builder del documento: Docente exige que el cuerpo coincida con él.
	private static Domain.Docentes.Docente Docente(string legajo, string documento, string email) =>
		new DocenteBuilder()
			.ConLegajo(legajo)
			.ConEmail(email)
			.ConDatosPersonales(new DatosPersonalesBuilder().ConDocumento(documento).ConEdad(40))
			.Build();

	/// <summary>
	/// Pisa el CUIL sin pasar por el dominio, como un legajo cargado antes de que el CUIL tuviera
	/// que corresponder al documento.
	/// </summary>
	/// <remarks>
	/// Con esa regla, dos docentes válidos no pueden compartir CUIL sin compartir documento, y ese
	/// choca antes contra el índice de persona. El índice de CUIL queda para los datos previos.
	/// </remarks>
	private static void ForzarCuil(Domain.Docentes.Docente docente, string cuil) =>
		typeof(Domain.Docentes.Docente).GetProperty(nameof(Domain.Docentes.Docente.CUIL))!.SetValue(docente, cuil);

	[RequiereSqlServerFact]
	public async Task Un_legajo_repetido_se_traduce_a_LegajoDocenteDuplicadoException()
	{
		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(Docente("910001", "39100010", "uno.910001@correo.com"));
			await primera.GuardarCambiosAsync();
		}

		using var segunda = CrearUnidadDeTrabajo();
		await segunda.Docentes.AgregarAsync(Docente("910001", "39100020", "dos.910001@correo.com"));

		await Should.ThrowAsync<LegajoDocenteDuplicadoException>(() => segunda.GuardarCambiosAsync());
	}

	[RequiereSqlServerFact]
	public async Task Un_CUIL_repetido_se_traduce_a_CuilDocenteDuplicadoException()
	{
		var primero = Docente("920001", "39200010", "uno.920001@correo.com");

		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(primero);
			await primera.GuardarCambiosAsync();
		}

		var segundo = Docente("920002", "39200020", "dos.920001@correo.com");
		ForzarCuil(segundo, primero.CUIL);

		using var segunda = CrearUnidadDeTrabajo();
		await segunda.Docentes.AgregarAsync(segundo);

		await Should.ThrowAsync<CuilDocenteDuplicadoException>(() => segunda.GuardarCambiosAsync());
	}

	/// <summary>
	/// El índice de email es de la tabla persona: sin traducción, la UI mostraba la DbUpdateException
	/// en inglés.
	/// </summary>
	[RequiereSqlServerFact]
	public async Task Un_email_repetido_se_traduce_a_EmailDuplicadoException()
	{
		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(Docente("930001", "39300010", "repetido.930001@correo.com"));
			await primera.GuardarCambiosAsync();
		}

		using var segunda = CrearUnidadDeTrabajo();
		await segunda.Docentes.AgregarAsync(Docente("930002", "39300020", "repetido.930001@correo.com"));

		await Should.ThrowAsync<EmailDuplicadoException>(() => segunda.GuardarCambiosAsync());
	}

	/// <remarks>
	/// Regresión: el alta rechazada seguía <c>Added</c> en el contexto de la pantalla, y el reintento
	/// con el correo corregido volvía a insertarla y fallaba por el correo viejo.
	/// </remarks>
	[RequiereSqlServerFact]
	public async Task Tras_un_alta_rechazada_el_reintento_corregido_se_guarda()
	{
		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(Docente("940001", "39400010", "repetido.940001@correo.com"));
			await primera.GuardarCambiosAsync();
		}

		using var pantalla = CrearUnidadDeTrabajo();
		await pantalla.Docentes.AgregarAsync(Docente("940002", "39400020", "repetido.940001@correo.com"));
		await Should.ThrowAsync<EmailDuplicadoException>(() => pantalla.GuardarCambiosAsync());

		await pantalla.Docentes.AgregarAsync(Docente("940002", "39400020", "corregido.940002@correo.com"));
		await pantalla.GuardarCambiosAsync();

		(await pantalla.Docentes.ExisteLegajoAsync("940002")).ShouldBeTrue();
	}

	/// <remarks>
	/// Regresión: en el perfil, Cancelar releía la entidad rastreada con el correo rechazado, y
	/// guardar otro bloque fallaba por él.
	/// </remarks>
	[RequiereSqlServerFact]
	public async Task Tras_una_modificacion_rechazada_se_vuelve_a_leer_lo_guardado()
	{
		var docente = Docente("950002", "39500020", "original.950002@correo.com");
		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(Docente("950001", "39500010", "repetido.950001@correo.com"));
			await primera.Docentes.AgregarAsync(docente);
			await primera.GuardarCambiosAsync();
		}

		using var pantalla = CrearUnidadDeTrabajo();
		var editado = await pantalla.Docentes.BuscarPorIDAsync(docente.Id);
		editado!.CambiarContacto("repetido.950001@correo.com", "3814999888");
		await Should.ThrowAsync<EmailDuplicadoException>(() => pantalla.GuardarCambiosAsync());

		var releido = await pantalla.Docentes.BuscarPorIDAsync(docente.Id);

		releido!.Email.ShouldBe("original.950002@correo.com");
	}
}
