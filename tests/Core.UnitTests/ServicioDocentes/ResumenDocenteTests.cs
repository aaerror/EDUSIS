using Core.ServicioDocentes;
using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.Exceptions;
using Core.UnitTests.Infraestructura;
using Domain.Catedras.Horarios;
using Domain.Catedras.SituacionesRevista;
using Domain.Docentes;
using Domain.Usuarios;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioDocentes;

/// <summary>
/// UI-72: la situación laboral del docente en una consulta. Puestos, licencias en curso,
/// designaciones vigentes con su carga horaria y horarios, y la cuenta.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class ResumenDocenteTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioDocente _servicio;

	public ResumenDocenteTests()
	{
		_servicio = _host.Resolver<IServicioDocente>();
	}

	private Docente SembrarDocente()
	{
		var docente = new DocenteBuilder().ConLegajo("123456").ConPuesto("Profesor", "Activo", DateTime.Today).Build();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		return docente;
	}

	[Fact]
	public async Task VerResumenDocenteAsync_con_un_docente_inexistente_lanza_DocenteNoEncontradoException() =>
		await Should.ThrowAsync<DocenteNoEncontradoException>(() => _servicio.VerResumenDocenteAsync(new DocenteIDRequest(Guid.NewGuid())));

	[Fact]
	public async Task VerResumenDocenteAsync_trae_legajo_y_puestos_y_sin_cuenta_deja_la_cuenta_nula()
	{
		var docente = SembrarDocente();

		var resumen = await _servicio.VerResumenDocenteAsync(new DocenteIDRequest(docente.Id));

		resumen.Legajo.ShouldBe("123456");
		resumen.Activo.ShouldBeTrue();
		resumen.Puestos.ShouldHaveSingleItem().Posicion.ShouldBe("Profesor");
		resumen.Cuenta.ShouldBeNull();
	}

	[Fact]
	public async Task VerResumenDocenteAsync_trae_la_cuenta_con_sus_roles()
	{
		var docente = SembrarDocente();
		_host.UnidadDeTrabajo.UsuariosFake.Sembrar(
			new UsuarioBuilder().ConDocente(docente.Id).ConUsername("ana.soto").ConRol(Rol.Docente.Descripcion).Build());

		var resumen = await _servicio.VerResumenDocenteAsync(new DocenteIDRequest(docente.Id));

		resumen.Cuenta.ShouldNotBeNull();
		resumen.Cuenta.Usuario.ShouldBe("ana.soto");
		resumen.Cuenta.Roles.ShouldBe(new[] { Rol.Docente.Descripcion });
	}

	/// <summary>Las rechazadas y finalizadas son historial: viven en la pantalla de licencias.</summary>
	[Fact]
	public async Task VerResumenDocenteAsync_trae_solo_las_licencias_pendientes_y_aprobadas()
	{
		var docente = SembrarDocente();
		var aprobada = new LicenciaBuilder().ConDocente(docente.Id).ConFechaInicio(DateTime.Today.AddDays(-10)).Aprobada().Build();
		var pendiente = new LicenciaBuilder().ConDocente(docente.Id).ConFechaInicio(DateTime.Today.AddDays(-5)).Build();
		var rechazada = new LicenciaBuilder().ConDocente(docente.Id).ConFechaInicio(DateTime.Today.AddDays(-20)).Build();
		rechazada.RechazarLicencia("Sin certificado");
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(pendiente);
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(aprobada);
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(rechazada);

		var resumen = await _servicio.VerResumenDocenteAsync(new DocenteIDRequest(docente.Id));

		resumen.Licencias.Select(x => x.LicenciaID).ShouldBe(new[] { aprobada.Id, pendiente.Id });
	}

	[Fact]
	public async Task VerResumenDocenteAsync_trae_las_designaciones_vigentes_con_horarios_y_suma_la_carga_horaria()
	{
		var docente = SembrarDocente();
		var enFunciones = new CatedraBuilder().ConMateria(Guid.NewGuid()).ConDivision(Guid.NewGuid()).ConCargaHoraria(4).Build();
		enFunciones.PonerEnFunciones(enFunciones.Designar(docente.Id, Cargo.Titular, DateTime.Today, null));
		enFunciones.AgregarHorario(Horario.Crear("Mañana", "Lunes", new TimeOnly(7, 30), 40));
		var relevada = new CatedraBuilder().ConMateria(Guid.NewGuid()).ConDivision(Guid.NewGuid()).ConCargaHoraria(3).Build();
		relevada.Designar(docente.Id, Cargo.Titular, DateTime.Today, null);
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(enFunciones);
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(relevada);

		var resumen = await _servicio.VerResumenDocenteAsync(new DocenteIDRequest(docente.Id));

		resumen.Designaciones.Count.ShouldBe(2);
		var designacion = resumen.Designaciones.Single(x => x.CatedraID == enFunciones.Id);
		designacion.EnFunciones.ShouldBeTrue();
		designacion.Cargo.ShouldBe("Titular");
		designacion.Horarios.ShouldHaveSingleItem().Dia.ShouldBe("Lunes");
		resumen.HorasDesignadas.ShouldBe(7);
		resumen.HorasEnFunciones.ShouldBe(4);
	}

	/// <summary>Una designación cerrada es historial de la cátedra, no carga del docente.</summary>
	[Fact]
	public async Task VerResumenDocenteAsync_omite_las_designaciones_cerradas()
	{
		var docente = SembrarDocente();
		var catedra = new CatedraBuilder().ConMateria(Guid.NewGuid()).ConDivision(Guid.NewGuid()).Build();
		catedra.Designar(docente.Id, Cargo.Interino, DateTime.Today.AddDays(-30), DateTime.Today.AddDays(-1));
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(catedra);

		var resumen = await _servicio.VerResumenDocenteAsync(new DocenteIDRequest(docente.Id));

		resumen.Designaciones.ShouldBeEmpty();
	}
}
