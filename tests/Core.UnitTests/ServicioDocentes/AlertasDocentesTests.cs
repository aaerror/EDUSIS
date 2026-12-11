using Core.ServicioDocentes;
using Core.UnitTests.Infraestructura;
using Domain.Docentes;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioDocentes;

/// <summary>
/// UI-84: <c>ConsultarAlertasDocentesAsync</c> agrupa a los docentes activos según los criterios
/// del dominio. Lo que se prueba acá es el agrupamiento y el alcance; cada criterio tiene sus
/// pruebas en <c>Domain.UnitTests</c>.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class AlertasDocentesTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioDocente _servicio;

	public AlertasDocentesTests()
	{
		_servicio = _host.Resolver<IServicioDocente>();
	}

	private Docente Sembrar(DocenteBuilder builder)
	{
		var docente = builder.Build();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		return docente;
	}

	private static DocenteBuilder ConPuestoActivo(string legajo) =>
		new DocenteBuilder().ConLegajo(legajo).ConPuesto("Profesor", "Activo", DateTime.Today);

	[Fact]
	public async Task Cada_docente_aparece_en_la_alerta_que_le_corresponde()
	{
		var pendienteHoy = Sembrar(new DocenteBuilder().ConLegajo("100001").ConPuesto(fechaInicio: DateTime.Today));
		var pendienteFuturo = Sembrar(new DocenteBuilder().ConLegajo("100002").ConPuesto(fechaInicio: DateTime.Today.AddDays(20)));
		var sinPuesto = Sembrar(new DocenteBuilder().ConLegajo("100003"));
		var conVencida = Sembrar(ConPuestoActivo("100004"));
		var conPorVencer = Sembrar(ConPuestoActivo("100005"));
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder().ConDocente(conVencida.Id)
			.ConFechaInicio(DateTime.Today.AddDays(-10)).ConFechaFin(DateTime.Today.AddDays(-2)).Aprobada().Build());
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder().ConDocente(conPorVencer.Id)
			.ConFechaInicio(DateTime.Today.AddDays(-3)).ConFechaFin(DateTime.Today.AddDays(2)).Aprobada().Build());

		var alertas = await _servicio.ConsultarAlertasDocentesAsync();

		alertas.PuestosPendientesDeActivar.ShouldBe(new[] { pendienteHoy.Id });
		alertas.PuestosPendientesAFuturo.ShouldBe(new[] { pendienteFuturo.Id });
		alertas.SinPuesto.ShouldBe(new[] { sinPuesto.Id });
		alertas.LicenciasVencidas.ShouldBe(new[] { conVencida.Id });
		alertas.LicenciasPorVencer.ShouldBe(new[] { conPorVencer.Id });
		alertas.ProximosAJubilarse.ShouldBeEmpty();
	}

	/// <remarks>Un desafectado no tiene nada que atender: su legajo está cerrado.</remarks>
	[Fact]
	public async Task Los_desafectados_no_entran_en_ninguna_alerta()
	{
		var desafectado = new DocenteBuilder().ConLegajo("100006").Build();
		desafectado.Desafectar();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(desafectado);

		var alertas = await _servicio.ConsultarAlertasDocentesAsync();

		alertas.SinPuesto.ShouldBeEmpty();
	}

	/// <remarks>Dos licencias a punto de vencer del mismo docente lo cuentan una vez: el conteo es de docentes.</remarks>
	[Fact]
	public async Task Un_docente_con_dos_licencias_por_vencer_cuenta_una_vez()
	{
		var docente = Sembrar(ConPuestoActivo("100007"));
		var primera = new LicenciaBuilder().ConDocente(docente.Id)
			.ConFechaInicio(DateTime.Today.AddDays(-3)).ConFechaFin(DateTime.Today.AddDays(1)).Aprobada().Build();
		var segunda = new LicenciaBuilder().ConDocente(docente.Id)
			.ConFechaInicio(DateTime.Today.AddDays(-2)).ConFechaFin(DateTime.Today.AddDays(3)).Aprobada().Build();
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(primera);
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(segunda);

		var alertas = await _servicio.ConsultarAlertasDocentesAsync();

		alertas.LicenciasPorVencer.ShouldBe(new[] { docente.Id });
	}

	[Fact]
	public async Task La_respuesta_trae_los_umbrales_del_dominio()
	{
		var alertas = await _servicio.ConsultarAlertasDocentesAsync();

		alertas.DiasDeAvisoDeVencimiento.ShouldBe(Domain.Licencias.Licencia.DiasDeAvisoDeVencimiento);
		alertas.MesesDeAvisoDeJubilacion.ShouldBe(Docente.MesesDeAvisoDeJubilacion);
	}
}
