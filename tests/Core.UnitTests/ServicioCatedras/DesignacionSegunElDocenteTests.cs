using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Requests;
using Core.ServicioCatedras.Exceptions;
using Core.ServicioDivisiones;
using Core.ServicioDivisiones.DTOs.Requests;
using Core.ServicioDocentes.Exceptions;
using Core.UnitTests.Infraestructura;
using Domain.Catedras.SituacionesRevista;
using Domain.Docentes.Exceptions;
using Domain.Docentes.Puestos;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioCatedras;

/// <summary>
/// Las reglas del docente que Core aplica al designarlo en una cátedra, al ponerlo en funciones y
/// al dejarlo a cargo de una división: el docente es otro agregado y sólo Core puede preguntarle.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class DesignacionSegunElDocenteTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioCatedra _catedras;
	private readonly IServicioDivision _divisiones;

	public DesignacionSegunElDocenteTests()
	{
		_catedras = _host.Resolver<IServicioCatedra>();
		_divisiones = _host.Resolver<IServicioDivision>();
	}

	private Domain.Docentes.Docente SembrarDocente(string? posicion = null)
	{
		var builder = new DocenteBuilder();
		if (posicion is not null)
		{
			builder.ConPuesto(posicion, nameof(EstadoPuesto.Activo), DateTime.Today);
		}

		var docente = builder.Build();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		return docente;
	}

	private Domain.Catedras.Catedra SembrarCatedra(Guid? divisionID = null)
	{
		var catedra = new CatedraBuilder().ConMateria(Guid.NewGuid()).ConDivision(divisionID ?? Guid.NewGuid()).Build();
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(catedra);
		return catedra;
	}

	#region Designar
	/// <remarks>
	/// Regresión: alcanzaba con que el Id existiera; se designaba a quien no tenía cargo de profesor.
	/// </remarks>
	[Fact]
	public async Task Designar_a_un_docente_sin_puesto_de_Profesor_lanza_DocenteSinCargoDeProfesor()
	{
		var catedra = SembrarCatedra();
		var docente = SembrarDocente(nameof(Posicion.Secretaria));

		await Should.ThrowAsync<DocenteSinCargoDeProfesorException>(() => _catedras.DesignarDocenteAsync(
			new DesignarDocenteRequest(catedra.Id, docente.Id, "Titular", DateTime.Today, null, null)));

		catedra.SituacionesRevista.ShouldBeEmpty();
	}

	[Fact]
	public async Task Designar_a_un_docente_desafectado_lanza_DocenteInactivo()
	{
		var catedra = SembrarCatedra();
		var docente = SembrarDocente(nameof(Posicion.Profesor));
		docente.Desafectar();

		await Should.ThrowAsync<DocenteInactivoException>(() => _catedras.DesignarDocenteAsync(
			new DesignarDocenteRequest(catedra.Id, docente.Id, "Titular", DateTime.Today, null, null)));
	}
	#endregion

	#region Poner en funciones
	/// <remarks>
	/// Regresión: ponía en funciones a quien estaba de licencia y deshacía el relevo de
	/// LicenciaActivadaEventHandler.
	/// </remarks>
	[Fact]
	public async Task Poner_en_funciones_a_un_docente_con_licencia_en_curso_lanza_DocenteEnLicencia()
	{
		var catedra = SembrarCatedra();
		var docente = SembrarDocente(nameof(Posicion.Profesor));
		var situacion = catedra.Designar(docente.Id, Cargo.Titular, DateTime.Today.AddDays(-10), null);
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder()
			.ConDocente(docente.Id)
			.ConFechaInicio(DateTime.Today.AddDays(-2))
			.Aprobada()
			.Build());

		await Should.ThrowAsync<DocenteEnLicenciaException>(
			() => _catedras.PonerEnFuncionesAsync(new PonerEnFuncionesRequest(catedra.Id, situacion)));

		catedra.DocenteEnFunciones().ShouldBeNull();
	}

	/// <remarks>
	/// Regresión: el control de dos aulas sólo corría al agregar un horario (CU-23).
	/// </remarks>
	[Fact]
	public async Task Poner_en_funciones_a_un_docente_cuya_otra_catedra_choca_en_horario_lanza_DocenteEnDosAulas()
	{
		var docente = SembrarDocente(nameof(Posicion.Profesor));

		var otra = SembrarCatedra();
		otra.AgregarHorario(new HorarioBuilder().Build());
		otra.Designar(docente.Id, Cargo.Titular, DateTime.Today.AddDays(-10), null);

		var catedra = SembrarCatedra();
		catedra.AgregarHorario(new HorarioBuilder().Build());
		var situacion = catedra.Designar(docente.Id, Cargo.Titular, DateTime.Today.AddDays(-10), null);

		await Should.ThrowAsync<DocenteEnDosAulasException>(
			() => _catedras.PonerEnFuncionesAsync(new PonerEnFuncionesRequest(catedra.Id, situacion)));
	}
	#endregion

	#region Preceptor
	/// <remarks>
	/// Regresión: un Id inexistente caía en la clave ajena de la base.
	/// </remarks>
	[Fact]
	public async Task Asignar_como_preceptor_a_un_docente_inexistente_lanza_DocenteNoEncontrado()
	{
		var division = new DivisionBuilder().Build();
		_host.UnidadDeTrabajo.DivisionesFake.Sembrar(division);

		await Should.ThrowAsync<DocenteNoEncontradoException>(() => _divisiones.AsignarPreceptorAsync(
			new RegistrarPreceptorRequest(division.CursoID, division.Id, Guid.NewGuid())));
	}

	[Fact]
	public async Task Asignar_como_preceptor_a_un_docente_sin_ese_cargo_lanza_DocenteSinCargoDePreceptor()
	{
		var division = new DivisionBuilder().Build();
		_host.UnidadDeTrabajo.DivisionesFake.Sembrar(division);
		var docente = SembrarDocente(nameof(Posicion.Profesor));

		await Should.ThrowAsync<DocenteSinCargoDePreceptorException>(() => _divisiones.AsignarPreceptorAsync(
			new RegistrarPreceptorRequest(division.CursoID, division.Id, docente.Id)));
	}
	#endregion
}
