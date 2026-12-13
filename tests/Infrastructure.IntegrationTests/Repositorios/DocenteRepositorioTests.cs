using Domain.Docentes;
using EDUSIS.TestSupport.Builders;
using EDUSIS.TestSupport.Infraestructura;
using Infrastructure.IntegrationTests.Infraestructura;
using Shouldly;
using Xunit;

namespace Infrastructure.IntegrationTests.Repositorios;

/// <summary>
/// Tests del repositorio de Docente con búsquedas, Include de Puestos y validaciones.
/// </summary>
public sealed class DocenteRepositorioTests : BaseIntegracion
{
	public DocenteRepositorioTests(SqlServerFixture fixture)
		: base(fixture)
	{
	}

	private async Task<Docente> SembrarDocenteAsync(string legajo, string apellido, string nombre, bool activo = true)
	{
		var docente = new DocenteBuilder()
			.ConDatosPersonales(new DatosPersonalesBuilder()
				.ConApellidoYNombre(apellido, nombre)
				.ConDocumento("30" + legajo)
				.ConEdad(40))
			.ConLegajo(legajo)
			// Email derivado del legajo: sin esto los dos docentes de una prueba nacen con el
			// maria.gonzalez@correo.com del PersonaBuilder y el segundo choca contra IX_persona_email,
			// que es único. Mismo defecto que tenía el helper de AlumnoRepositorioTests.
			.ConEmail($"docente.{legajo}@correo.com")
			.ConPuesto()
			.Build();

		if (!activo)
		{
			docente.Desafectar();
		}

		await using var contexto = Fixture.CrearContexto();
		contexto.Add(docente);
		await contexto.SaveChangesAsync();
		return docente;
	}

	[RequiereSqlServerFact]
	public async Task BuscarPorIDAsync_carga_el_docente_con_sus_puestos()
	{
		var sembrado = await SembrarDocenteAsync("100200", "Ibáñez", "María");

		using var uow = CrearUnidadDeTrabajo();

		var docente = await uow.Docentes.BuscarPorIDAsync(sembrado.Id);

		docente.ShouldNotBeNull();
		docente!.Puestos.Count.ShouldBe(1);
	}

	[RequiereSqlServerFact]
	public async Task BuscarActivosAsync_devuelve_solo_los_docentes_activos()
	{
		await SembrarDocenteAsync("100300", "Ñandú", "Carla", activo: true);
		await SembrarDocenteAsync("100400", "Paz", "Luis", activo: false);

		using var uow = CrearUnidadDeTrabajo();

		var activos = await uow.Docentes.BuscarActivosAsync();

		activos.Count.ShouldBe(1);
		activos.Single().DatosPersonales.Apellido.ShouldBe("Ñandú");
	}

	[RequiereSqlServerFact]
	public async Task ExisteDocenteConLegajoAsync_retorna_true_cuando_existe_docente_con_ese_legajo()
	{
		var sembrado = await SembrarDocenteAsync("100500", "Domínguez", "Rocío");

		using var uow = CrearUnidadDeTrabajo();

		(await uow.Docentes.ExisteDocenteConLegajoAsync(sembrado.Id, "100500")).ShouldBeTrue();
		(await uow.Docentes.ExisteDocenteConLegajoAsync(sembrado.Id, "999999")).ShouldBeFalse();
		(await uow.Docentes.ExisteDocenteConLegajoAsync(Guid.NewGuid(), "100500")).ShouldBeFalse();
	}

	[RequiereSqlServerFact]
	public async Task ExisteCuilAsync_es_true_cuando_el_cuil_ya_existe()
	{
		var sembrado = await SembrarDocenteAsync("100600", "Romero", "Ana");

		using var uow = CrearUnidadDeTrabajo();

		(await uow.Docentes.ExisteCuilAsync(sembrado.CUIL)).ShouldBeTrue();
		(await uow.Docentes.ExisteCuilAsync("20000000009")).ShouldBeFalse();
	}

	[RequiereSqlServerFact]
	public async Task BuscarSegunNombreCompletoAsync_encuentra_por_coincidencia_parcial_de_apellido()
	{
		await SembrarDocenteAsync("100700", "Fernández", "Pedro");

		using var uow = CrearUnidadDeTrabajo();

		var resultado = await uow.Docentes.BuscarSegunNombreCompletoAsync("fern");

		resultado.Count.ShouldBe(1);
		resultado.Single().DatosPersonales.Apellido.ShouldBe("Fernández");
	}

	/// <summary>
	/// Antes se comparaba la frase entera contra el nombre y contra el apellido por separado, así
	/// que "Juan Pérez" no encontraba a Pérez, Juan.
	/// </summary>
	[RequiereSqlServerFact]
	public async Task BuscarSegunNombreCompletoAsync_encuentra_por_nombre_y_apellido_juntos()
	{
		var juan = await SembrarDocenteAsync("100800", "Pérez", "Juan");
		await SembrarDocenteAsync("100810", "Pérez", "Marta");
		await SembrarDocenteAsync("100820", "Gómez", "Juan");

		using var uow = CrearUnidadDeTrabajo();

		var resultado = await uow.Docentes.BuscarSegunNombreCompletoAsync("Juan Pérez");

		resultado.Select(x => x.Id).ShouldBe(new[] { juan.Id });
	}

	[RequiereSqlServerFact]
	public async Task BuscarSegunNombreCompletoAsync_con_digitos_encuentra_por_legajo()
	{
		var buscado = await SembrarDocenteAsync("100900", "Sosa", "Elena");
		await SembrarDocenteAsync("100910", "Sosa", "Inés");

		using var uow = CrearUnidadDeTrabajo();

		var resultado = await uow.Docentes.BuscarSegunNombreCompletoAsync("100900");

		resultado.Select(x => x.Id).ShouldBe(new[] { buscado.Id });
	}

	[RequiereSqlServerFact]
	public async Task BuscarSegunNombreCompletoAsync_toma_los_comodines_del_usuario_como_texto()
	{
		await SembrarDocenteAsync("101000", "Luna", "Paula");

		using var uow = CrearUnidadDeTrabajo();

		(await uow.Docentes.BuscarSegunNombreCompletoAsync("%")).ShouldBeEmpty();
		(await uow.Docentes.BuscarSegunNombreCompletoAsync("L_na")).ShouldBeEmpty();
	}

	/// <remarks>
	/// Trae los puestos: el índice de Docentes los muestra y filtra por posición y estado. Antes la
	/// consulta los omitía y esta prueba fijaba esa omisión.
	/// </remarks>
	[RequiereSqlServerFact]
	public async Task BuscarLegajosAsync_carga_los_puestos_y_filtra_activos_si_se_pide()
	{
		await SembrarDocenteAsync("101100", "Vera", "Ana", activo: true);
		await SembrarDocenteAsync("101200", "Vera", "Ema", activo: false);

		using var uow = CrearUnidadDeTrabajo();

		var activos = await uow.Docentes.BuscarLegajosAsync(soloActivos: true);
		var todos = await uow.Docentes.BuscarLegajosAsync(soloActivos: false);

		activos.Select(x => x.DatosPersonales.Nombre).ShouldBe(new[] { "Ana" });
		todos.Count.ShouldBe(2);
		// Desafectar borra los puestos pendientes, así que sólo la activa conserva el suyo.
		todos.Single(x => x.DatosPersonales.Nombre == "Ana").Puestos.Count.ShouldBe(1);
		todos.Single(x => x.DatosPersonales.Nombre == "Ema").Puestos.ShouldBeEmpty();
	}
}
