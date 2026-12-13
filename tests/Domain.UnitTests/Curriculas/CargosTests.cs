using Domain.Catedras.SituacionesRevista;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Curriculas;

/// <summary>
/// Jerarquía de cargos (<see cref="Cargos.DeMayorJerarquia"/>) y cargos con que un docente revista
/// en una cátedra en una fecha (<c>Catedra.CargosDe</c>).
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class CargosTests
{
	#region Jerarquía
	[Theory]
	[InlineData(new[] { Cargo.Suplente, Cargo.Titular }, Cargo.Titular)]
	[InlineData(new[] { Cargo.Interino, Cargo.Titular, Cargo.Suplente }, Cargo.Titular)]
	[InlineData(new[] { Cargo.Suplente, Cargo.Interino }, Cargo.Interino)]
	[InlineData(new[] { Cargo.Suplente, Cargo.Suplente }, Cargo.Suplente)]
	[InlineData(new[] { Cargo.Interino }, Cargo.Interino)]
	public void Manda_el_cargo_de_mayor_jerarquia(Cargo[] cargos, Cargo esperado)
	{
		Cargos.DeMayorJerarquia(cargos).ShouldBe(esperado);
	}

	[Fact]
	public void Sin_cargos_no_hay_cargo_de_mayor_jerarquia()
	{
		Cargos.DeMayorJerarquia(Array.Empty<Cargo>()).ShouldBeNull();
	}
	#endregion

	#region Cargos de un docente en una cátedra
	[Fact]
	public void CargosDe_devuelve_las_designaciones_del_docente_vigentes_en_la_fecha()
	{
		var docente = Guid.NewGuid();
		var catedra = new CatedraBuilder().Build();
		catedra.Designar(docente, Cargo.Titular, DateTime.Today.AddYears(-1), null);
		catedra.Designar(Guid.NewGuid(), Cargo.Suplente, DateTime.Today, DateTime.Today.AddDays(30), catedra.OcupanteVigente()!.Id);

		catedra.CargosDe(docente, DateTime.Today).ShouldBe(new[] { Cargo.Titular });
	}

	[Fact]
	public void CargosDe_no_cuenta_una_designacion_que_todavia_no_empezo_o_ya_termino_en_la_fecha()
	{
		var docente = Guid.NewGuid();
		var catedra = new CatedraBuilder().Build();
		catedra.Designar(docente, Cargo.Interino, DateTime.Today.AddDays(-10), DateTime.Today.AddDays(10));

		catedra.CargosDe(docente, DateTime.Today.AddDays(-11)).ShouldBeEmpty();
		catedra.CargosDe(docente, DateTime.Today.AddDays(10)).ShouldBe(new[] { Cargo.Interino });
		catedra.CargosDe(docente, DateTime.Today.AddDays(11)).ShouldBeEmpty();
	}
	#endregion
}
