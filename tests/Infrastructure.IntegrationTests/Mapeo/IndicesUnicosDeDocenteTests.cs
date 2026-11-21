using Core.ServicioDocentes.Exceptions;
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

	private static Domain.Docentes.Docente Docente(string legajo, string cuil, string documento, string email) =>
		new DocenteBuilder()
			.ConLegajo(legajo)
			.ConCuil(cuil)
			.ConEmail(email)
			.ConDatosPersonales(new DatosPersonalesBuilder().ConDocumento(documento).ConEdad(40))
			.Build();

	[RequiereSqlServerFact]
	public async Task Un_legajo_repetido_se_traduce_a_LegajoDocenteDuplicadoException()
	{
		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(Docente("910001", "20910001001", "39100010", "uno.910001@correo.com"));
			await primera.GuardarCambiosAsync();
		}

		using var segunda = CrearUnidadDeTrabajo();
		await segunda.Docentes.AgregarAsync(Docente("910001", "20910002002", "39100020", "dos.910001@correo.com"));

		await Should.ThrowAsync<LegajoDocenteDuplicadoException>(() => segunda.GuardarCambiosAsync());
	}

	[RequiereSqlServerFact]
	public async Task Un_CUIL_repetido_se_traduce_a_CuilDocenteDuplicadoException()
	{
		using (var primera = CrearUnidadDeTrabajo())
		{
			await primera.Docentes.AgregarAsync(Docente("920001", "20920001001", "39200010", "uno.920001@correo.com"));
			await primera.GuardarCambiosAsync();
		}

		using var segunda = CrearUnidadDeTrabajo();
		await segunda.Docentes.AgregarAsync(Docente("920002", "20920001001", "39200020", "dos.920001@correo.com"));

		await Should.ThrowAsync<CuilDocenteDuplicadoException>(() => segunda.GuardarCambiosAsync());
	}
}
