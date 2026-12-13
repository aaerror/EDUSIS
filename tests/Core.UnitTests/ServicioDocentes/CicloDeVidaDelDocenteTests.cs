using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.ServicioDocentes.Exceptions;
using Core.UnitTests.Infraestructura;
using Domain.Catedras.SituacionesRevista;
using Domain.Docentes.Puestos;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioDocentes;

/// <summary>
/// Baja, reactivación, corrección de identificación y revocación de puestos de
/// <see cref="IServicioDocente"/>: las guardas que cruzan a otros agregados.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class CicloDeVidaDelDocenteTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioDocente _servicio;

	public CicloDeVidaDelDocenteTests()
	{
		_servicio = _host.Resolver<IServicioDocente>();
	}

	private Domain.Docentes.Docente SembrarDocente(Action<DocenteBuilder>? configurar = null)
	{
		var builder = new DocenteBuilder();
		configurar?.Invoke(builder);

		var docente = builder.Build();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		return docente;
	}

	private void DesignarEnUnaCatedra(Guid docenteID)
	{
		var catedra = new CatedraBuilder().Build();
		catedra.Designar(docenteID, Cargo.Titular, DateTime.Today.AddDays(-10), null);
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(catedra);
	}

	private void PonerAlFrenteDeUnaDivision(Guid docenteID)
	{
		var division = new DivisionBuilder().Build();
		division.AsignarPreceptor(docenteID);
		_host.UnidadDeTrabajo.DivisionesFake.Sembrar(division);
	}

	#region Desafectar
	/// <remarks>
	/// Regresión: la baja no tenía guardas y era más permisiva que el borrado físico.
	/// </remarks>
	[Fact]
	public async Task Desafectar_con_designaciones_vigentes_lanza_DesafectacionConDesignacionesVigentes_y_no_guarda()
	{
		var docente = SembrarDocente();
		DesignarEnUnaCatedra(docente.Id);

		await Should.ThrowAsync<DesafectacionConDesignacionesVigentesException>(
			() => _servicio.DesafectarDocenteAsync(new DocenteIDRequest(docente.Id)));

		docente.Activo.ShouldBeTrue();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(0);
	}

	[Fact]
	public async Task Desafectar_al_preceptor_de_una_division_lanza_DesafectacionDePreceptor()
	{
		var docente = SembrarDocente();
		PonerAlFrenteDeUnaDivision(docente.Id);

		await Should.ThrowAsync<DesafectacionDePreceptorException>(
			() => _servicio.DesafectarDocenteAsync(new DocenteIDRequest(docente.Id)));
	}

	/// <remarks>
	/// Un desafectado no ingresa al sistema: desafectar a la única cuenta de administrador dejaba
	/// al sistema sin forma de administrarse.
	/// </remarks>
	[Fact]
	public async Task Desafectar_al_ultimo_administrador_lanza_DesafectacionDelUltimoAdministrador()
	{
		var docente = SembrarDocente();
		_host.UnidadDeTrabajo.UsuariosFake.Sembrar(new UsuarioBuilder().ConDocente(docente.Id).ConRol("Administrador").Build());

		await Should.ThrowAsync<DesafectacionDelUltimoAdministradorException>(
			() => _servicio.DesafectarDocenteAsync(new DocenteIDRequest(docente.Id)));
	}

	[Fact]
	public async Task Desafectar_sin_bloqueos_cierra_el_legajo_y_sus_puestos_y_guarda()
	{
		var docente = SembrarDocente(x => x.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today));

		await _servicio.DesafectarDocenteAsync(new DocenteIDRequest(docente.Id));

		docente.Activo.ShouldBeFalse();
		docente.Puestos.ShouldHaveSingleItem().Estado.ShouldBe(EstadoPuesto.Inactivo);
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	/// <remarks>
	/// La consulta del diálogo y las guardas del caso de uso salen de la misma cuenta: la pantalla
	/// no puede prometer una baja que Core rechaza.
	/// </remarks>
	[Fact]
	public async Task ConsultarImpactoDesafectacion_informa_bloqueos_y_lo_que_se_cierra()
	{
		var docente = SembrarDocente(x => x
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today)
			.ConPuesto(nameof(Posicion.Preceptor), nameof(EstadoPuesto.Pendiente), DateTime.Today.AddDays(5)));
		PonerAlFrenteDeUnaDivision(docente.Id);
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder().ConDocente(docente.Id).Build());

		var impacto = await _servicio.ConsultarImpactoDesafectacionDocenteAsync(new DocenteIDRequest(docente.Id));

		impacto.EstaBloqueado.ShouldBeTrue();
		impacto.DivisionesACargo.ShouldBe(1);
		impacto.PuestosActivos.ShouldBe(1);
		impacto.PuestosPendientes.ShouldBe(1);
		impacto.LicenciasPendientes.ShouldBe(1);
	}
	#endregion

	#region Reactivar y listar
	[Fact]
	public async Task Reactivar_reabre_el_legajo_de_un_desafectado_y_guarda()
	{
		var docente = SembrarDocente();
		docente.Desafectar();

		await _servicio.ReactivarDocenteAsync(new DocenteIDRequest(docente.Id));

		docente.Activo.ShouldBeTrue();
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	/// <remarks>
	/// Regresión: el índice sólo traía activos y un desafectado desaparecía de la pantalla.
	/// </remarks>
	[Fact]
	public async Task ListarDocentesAsync_incluye_a_los_desafectados()
	{
		SembrarDocente();
		var desafectado = SembrarDocente();
		desafectado.Desafectar();

		var docentes = await _servicio.ListarDocentesAsync();

		docentes.Count.ShouldBe(2);
		docentes.ShouldContain(x => x.DocenteID == desafectado.Id && !x.Activo);
	}

	/// <summary>
	/// El índice filtra por posición y estado del puesto y marca a quien está de licencia: los datos
	/// llegan en cada legajo, sin una consulta por fila.
	/// </summary>
	[Fact]
	public async Task ListarDocentesAsync_informa_los_puestos_vigentes_y_la_licencia_en_curso()
	{
		var docente = SembrarDocente(x => x
			.ConPuesto("Profesor", "Activo", DateTime.Today.AddYears(-1))
			.ConPuesto("Preceptor", "Pendiente", DateTime.Today.AddDays(10)));
		var sinLicencia = SembrarDocente();
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder().ConDocente(docente.Id).ConFechaInicio(DateTime.Today.AddDays(-1)).Aprobada().Build());

		var docentes = await _servicio.ListarDocentesAsync();

		var legajo = docentes.Single(x => x.DocenteID == docente.Id);
		legajo.EnLicencia.ShouldBeTrue();
		legajo.Puestos.ShouldNotBeNull();
		legajo.Puestos.ShouldBe(new[]
		{
			new PuestoEnIndiceResponse("Profesor", "Activo"),
			new PuestoEnIndiceResponse("Preceptor", "Pendiente")
		}, ignoreOrder: true);
		docentes.Single(x => x.DocenteID == sinLicencia.Id).EnLicencia.ShouldBeFalse();
	}
	#endregion

	#region Corregir identificación
	[Fact]
	public async Task CorregirIdentificacion_cambia_legajo_cuil_y_documento_y_guarda()
	{
		var docente = SembrarDocente();

		await _servicio.CorregirIdentificacionDocenteAsync(
			new CorregirIdentificacionDocenteRequest(docente.Id, "654321", "27301112233", "30111223"));

		docente.Legajo.ShouldBe("654321");
		docente.CUIL.ShouldBe("27301112233");
		docente.DatosPersonales.Documento.ShouldBe("30111223");
		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	/// <remarks>
	/// La unicidad excluye al propio docente: guardar el bloque sin cambios no choca consigo mismo.
	/// </remarks>
	[Fact]
	public async Task CorregirIdentificacion_con_los_mismos_datos_no_se_rechaza_a_si_misma()
	{
		var docente = SembrarDocente();

		await _servicio.CorregirIdentificacionDocenteAsync(new CorregirIdentificacionDocenteRequest(
			docente.Id, docente.Legajo, docente.CUIL, docente.DatosPersonales.Documento));

		_host.UnidadDeTrabajo.CantidadDeGuardados.ShouldBe(1);
	}

	[Fact]
	public async Task CorregirIdentificacion_con_el_legajo_de_otro_docente_lanza_LegajoDocenteDuplicado()
	{
		var otro = SembrarDocente(x => x.ConLegajo("111111"));
		var docente = SembrarDocente(x => x.ConLegajo("222222"));

		await Should.ThrowAsync<LegajoDocenteDuplicadoException>(() => _servicio.CorregirIdentificacionDocenteAsync(
			new CorregirIdentificacionDocenteRequest(docente.Id, otro.Legajo, docente.CUIL, docente.DatosPersonales.Documento)));
	}

	[Fact]
	public async Task CorregirIdentificacion_con_el_documento_de_otra_persona_lanza_DocumentoDocenteDuplicado()
	{
		var docente = SembrarDocente();
		_host.UnidadDeTrabajo.DocentesFake.DocumentosDeOtrasPersonas.Add("30999888");

		await Should.ThrowAsync<DocumentoDocenteDuplicadoException>(() => _servicio.CorregirIdentificacionDocenteAsync(
			new CorregirIdentificacionDocenteRequest(docente.Id, docente.Legajo, docente.CUIL, "30999888")));
	}
	#endregion

	#region Revocar puesto
	/// <remarks>
	/// Regresión: se revocaba el puesto de Preceptor de quien seguía a cargo de una división.
	/// </remarks>
	[Fact]
	public async Task Revocar_el_puesto_de_Preceptor_de_quien_tiene_una_division_lanza_RevocacionDePuestoDePreceptorEnUso()
	{
		var docente = SembrarDocente(x => x.ConPuesto(nameof(Posicion.Preceptor), nameof(EstadoPuesto.Activo), DateTime.Today));
		PonerAlFrenteDeUnaDivision(docente.Id);
		var puesto = docente.Puestos.Single();

		await Should.ThrowAsync<RevocacionDePuestoDePreceptorEnUsoException>(() => _servicio.RevocarPuestoDocenteAsync(
			new RevocarPuestoDocenteRequest(docente.Id, puesto.Id, null)));

		puesto.Estado.ShouldBe(EstadoPuesto.Activo);
	}

	[Fact]
	public async Task Revocar_el_puesto_de_Profesor_de_quien_tiene_designaciones_vigentes_lanza_RevocacionDePuestoDeProfesorEnUso()
	{
		var docente = SembrarDocente(x => x.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today));
		DesignarEnUnaCatedra(docente.Id);
		var puesto = docente.Puestos.Single();

		await Should.ThrowAsync<RevocacionDePuestoDeProfesorEnUsoException>(() => _servicio.RevocarPuestoDocenteAsync(
			new RevocarPuestoDocenteRequest(docente.Id, puesto.Id, null)));
	}
	#endregion
}
