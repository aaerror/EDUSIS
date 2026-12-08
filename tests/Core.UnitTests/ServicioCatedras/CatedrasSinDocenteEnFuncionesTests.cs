using Core.ServicioCatedras;
using Core.ServicioCatedras.DTOs.Requests;
using Core.UnitTests.Infraestructura;
using Domain.Catedras;
using Domain.Catedras.SituacionesRevista;
using Domain.Docentes;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Core.UnitTests.ServicioCatedras;

/// <summary>
/// CORE-40: las cátedras sin nadie frente al curso, con lo que falta para cubrirlas (ocupante y
/// suplente vigentes) y lo necesario para saltar a sus designaciones (curso y materia).
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class CatedrasSinDocenteEnFuncionesTests
{
	private readonly HostDeServicios _host = new();
	private readonly IServicioCatedra _servicio;

	public CatedrasSinDocenteEnFuncionesTests()
	{
		_servicio = _host.Resolver<IServicioCatedra>();
	}

	#region Sembrado
	private Docente SembrarDocente()
	{
		var docente = new DocenteBuilder().ConPuesto("Profesor", "Activo", DateTime.Today).Build();
		_host.UnidadDeTrabajo.DocentesFake.Sembrar(docente);
		return docente;
	}

	private Catedra SembrarCatedra(Guid? divisionID = null)
	{
		var catedra = new CatedraBuilder()
			.ConMateria(Guid.NewGuid())
			.ConDivision(divisionID ?? Guid.NewGuid())
			.Build();
		_host.UnidadDeTrabajo.CatedrasFake.Sembrar(catedra);
		return catedra;
	}
	#endregion

	[Fact]
	public async Task ListarCatedrasSinDocenteEnFuncionesAsync_omite_las_que_tienen_a_alguien_en_funciones()
	{
		var docente = SembrarDocente();
		var cubierta = SembrarCatedra();
		cubierta.PonerEnFunciones(cubierta.Designar(docente.Id, Cargo.Titular, DateTime.Today, null));
		var vacia = SembrarCatedra();

		var catedras = await _servicio.ListarCatedrasSinDocenteEnFuncionesAsync();

		catedras.ShouldHaveSingleItem().CatedraID.ShouldBe(vacia.Id);
		(await _servicio.ContarCatedrasSinDocenteEnFuncionesAsync()).ShouldBe(1);
	}

	[Fact]
	public async Task ListarCatedrasSinDocenteEnFuncionesAsync_rotula_la_division_con_su_curso_y_lleva_el_curso_para_el_salto()
	{
		var curso = new CursoBuilder().ConGrado("Primero").Build();
		_host.UnidadDeTrabajo.CursosFake.Sembrar(curso);
		var division = new DivisionBuilder().ConCurso(curso.Id).ConDescripcion("A").Build();
		_host.UnidadDeTrabajo.DivisionesFake.Sembrar(division);
		SembrarCatedra(division.Id);

		var catedra = (await _servicio.ListarCatedrasSinDocenteEnFuncionesAsync()).ShouldHaveSingleItem();

		catedra.Division.ShouldBe("1° Año A");
		catedra.CursoID.ShouldBe(curso.Id);
	}

	[Fact]
	public async Task ListarCatedrasSinDocenteEnFuncionesAsync_sin_designaciones_no_tiene_ocupante_ni_suplente()
	{
		SembrarCatedra();

		var catedra = (await _servicio.ListarCatedrasSinDocenteEnFuncionesAsync()).ShouldHaveSingleItem();

		catedra.Ocupante.ShouldBeNull();
		catedra.Suplente.ShouldBeNull();
	}

	[Fact]
	public async Task ListarCatedrasSinDocenteEnFuncionesAsync_nombra_al_ocupante_relevado_y_a_su_suplente_vigente()
	{
		var titular = SembrarDocente();
		var suplente = SembrarDocente();
		var catedra = SembrarCatedra();
		var designacionTitular = catedra.Designar(titular.Id, Cargo.Titular, DateTime.Today, null);
		catedra.Designar(suplente.Id, Cargo.Suplente, DateTime.Today, DateTime.Today.AddDays(30), designacionTitular);
		var nombres = await _host.UnidadDeTrabajo.DocentesFake.NombresAsync(new[] { titular.Id, suplente.Id });

		var resultado = (await _servicio.ListarCatedrasSinDocenteEnFuncionesAsync()).ShouldHaveSingleItem();

		resultado.Ocupante.ShouldBe(nombres[titular.Id]);
		resultado.Suplente.ShouldBe(nombres[suplente.Id]);
	}

	/// <summary>
	/// El suplente en funciones toma una licencia: la cátedra queda sin nadie y su suplente vigente es
	/// el mismo docente de licencia. Informarlo lleva a "poner en funciones al suplente", que
	/// <c>PonerEnFuncionesAsync</c> rechaza; lo que falta es designar otro.
	/// </summary>
	[Fact]
	public async Task ListarCatedrasSinDocenteEnFuncionesAsync_no_informa_un_suplente_con_licencia_en_curso()
	{
		var titular = SembrarDocente();
		var suplente = SembrarDocente();
		var catedra = SembrarCatedra();
		var designacionTitular = catedra.Designar(titular.Id, Cargo.Titular, DateTime.Today, null);
		catedra.PonerEnFunciones(catedra.Designar(suplente.Id, Cargo.Suplente, DateTime.Today, DateTime.Today.AddDays(30), designacionTitular));
		catedra.RelevarDeFunciones();
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder().ConDocente(suplente.Id).Aprobada().Build());
		var nombres = await _host.UnidadDeTrabajo.DocentesFake.NombresAsync(new[] { titular.Id });

		var resultado = (await _servicio.ListarCatedrasSinDocenteEnFuncionesAsync()).ShouldHaveSingleItem();

		resultado.Ocupante.ShouldBe(nombres[titular.Id]);
		resultado.Suplente.ShouldBeNull();
	}

	/// <summary>Sólo la licencia en curso lo aparta: pendiente todavía no lo saca del aula.</summary>
	[Fact]
	public async Task ListarCatedrasSinDocenteEnFuncionesAsync_informa_al_suplente_con_licencia_pendiente()
	{
		var titular = SembrarDocente();
		var suplente = SembrarDocente();
		var catedra = SembrarCatedra();
		var designacionTitular = catedra.Designar(titular.Id, Cargo.Titular, DateTime.Today, null);
		catedra.Designar(suplente.Id, Cargo.Suplente, DateTime.Today, DateTime.Today.AddDays(30), designacionTitular);
		_host.UnidadDeTrabajo.LicenciasFake.Sembrar(new LicenciaBuilder().ConDocente(suplente.Id).Build());

		var resultado = (await _servicio.ListarCatedrasSinDocenteEnFuncionesAsync()).ShouldHaveSingleItem();

		resultado.Suplente.ShouldNotBeNull();
	}

	/// <summary>
	/// Lo que muestra Licencias al aprobar: las cátedras que el docente dejó sin cubrir, no las vacías
	/// de otros ni aquellas donde su designación ya se cerró.
	/// </summary>
	[Fact]
	public async Task ListarCatedrasSinDocenteSegunDocenteAsync_trae_solo_las_que_el_docente_dejo_sin_cubrir()
	{
		var docente = SembrarDocente();
		var otro = SembrarDocente();

		var relevada = SembrarCatedra();
		relevada.PonerEnFunciones(relevada.Designar(docente.Id, Cargo.Titular, DateTime.Today, null));
		relevada.RelevarDeFunciones();

		var cubiertaPorOtro = SembrarCatedra();
		cubiertaPorOtro.Designar(docente.Id, Cargo.Titular, DateTime.Today, null);
		cubiertaPorOtro.PonerEnFunciones(cubiertaPorOtro.Designar(otro.Id, Cargo.Suplente, DateTime.Today, DateTime.Today.AddDays(10), cubiertaPorOtro.OcupanteVigente()!.Id));

		SembrarCatedra();

		var catedras = await _servicio.ListarCatedrasSinDocenteSegunDocenteAsync(new ListarCatedrasSegunDocenteRequest(docente.Id));

		catedras.ShouldHaveSingleItem().CatedraID.ShouldBe(relevada.Id);
	}
}
