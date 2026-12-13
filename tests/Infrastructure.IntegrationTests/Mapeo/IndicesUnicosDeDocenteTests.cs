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
}
