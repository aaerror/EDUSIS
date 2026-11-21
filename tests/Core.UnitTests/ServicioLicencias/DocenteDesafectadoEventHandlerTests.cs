using Core.ServicioLicencias.Events;
using Domain.Docentes.DomainEvents;
using Domain.Licencias;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using EDUSIS.TestSupport.Fakes;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioLicencias;

/// <summary>
/// <see cref="DocenteDesafectadoEventHandler"/> contra el fake: qué licencias cierra la baja.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class DocenteDesafectadoEventHandlerTests
{
	private readonly UnitOfWorkFake _unidadDeTrabajo = new();
	private readonly DocenteDesafectadoEventHandler _handler;
	private readonly Guid _docente = Guid.NewGuid();


	public DocenteDesafectadoEventHandlerTests()
	{
		_handler = new DocenteDesafectadoEventHandler(_unidadDeTrabajo);
	}

	private Licencia Sembrar(LicenciaBuilder builder)
	{
		var licencia = builder.ConDocente(_docente).Build();
		_unidadDeTrabajo.LicenciasFake.Sembrar(licencia);
		return licencia;
	}

	private Task Desafectar() =>
		_handler.Handle(new DocenteDesafectadoDomainEvent(_docente), CancellationToken.None);

	/// <remarks>
	/// Regresión: el evento no tenía handler y la baja dejaba solicitudes esperando aprobación.
	/// </remarks>
	[Fact]
	public async Task Rechaza_las_licencias_pendientes()
	{
		var pendiente = Sembrar(new LicenciaBuilder());

		await Desafectar();

		pendiente.Estado.ShouldBe(Estado.Rechazada);
	}

	[Fact]
	public async Task Finaliza_hoy_las_licencias_en_curso()
	{
		var enCurso = Sembrar(new LicenciaBuilder().ConFechaInicio(DateTime.Today.AddDays(-3)).Aprobada());

		await Desafectar();

		enCurso.Estado.ShouldBe(Estado.Finalizada);
		enCurso.Periodo.FechaFin.ShouldBe(DateTime.Today);
	}

	[Fact]
	public async Task No_toca_las_licencias_ya_finalizadas_ni_las_de_otro_docente()
	{
		var finalizada = Sembrar(new LicenciaBuilder().ConFechaInicio(DateTime.Today.AddDays(-10)).Aprobada());
		finalizada.FinalizarLicencia();
		var ajena = new LicenciaBuilder().ConDocente(Guid.NewGuid()).Build();
		_unidadDeTrabajo.LicenciasFake.Sembrar(ajena);

		await Desafectar();

		finalizada.Estado.ShouldBe(Estado.Finalizada);
		ajena.Estado.ShouldBe(Estado.Pendiente);
	}
}
