using Domain.Curriculas;
using Domain.Cursantes;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Curriculas;

/// <summary><see cref="CurriculaDelCiclo"/>: con qué currícula se cursó cada ciclo lectivo.</summary>
[Trait("Categoria", Categorias.Unidad)]
public class CurriculaDelCicloTests
{
	private static Curricula Curricula(DateTime desde, DateTime? hasta = null) =>
		new CurriculaBuilder().ConFechaInicio(desde).ConFechaFin(hasta).Build();

	private static Curricula? Elegir(string ciclo, params Curricula[] curriculas) =>
		CurriculaDelCiclo.Elegir(curriculas, CicloLectivo.Crear(ciclo));

	[Fact]
	public void Un_ciclo_anterior_conserva_su_curricula_aunque_hoy_rija_otra()
	{
		var anterior = Curricula(new DateTime(2023, 3, 1), new DateTime(2025, 2, 10));
		var actual = Curricula(new DateTime(2025, 2, 10));

		Elegir("2024", actual, anterior).ShouldBe(anterior);
		Elegir("2025", anterior, actual).ShouldBe(actual);
		Elegir("2026", anterior, actual).ShouldBe(actual);
	}

	[Fact]
	public void Un_plan_registrado_en_diciembre_no_se_queda_con_el_ciclo_que_termina()
	{
		var anterior = Curricula(new DateTime(2023, 3, 1), new DateTime(2025, 12, 15));
		var nueva = Curricula(new DateTime(2025, 12, 15));

		Elegir("2025", anterior, nueva).ShouldBe(anterior);
		Elegir("2026", anterior, nueva).ShouldBe(nueva);
	}

	[Fact]
	public void Un_ciclo_anterior_a_todas_usa_la_primera_posterior()
	{
		var primera = Curricula(new DateTime(2025, 3, 1), new DateTime(2026, 2, 1));
		var segunda = Curricula(new DateTime(2026, 2, 1));

		Elegir("2023", segunda, primera).ShouldBe(primera);
	}

	[Fact]
	public void Sin_curricula_en_el_ciclo_ni_despues_no_hay_ninguna()
	{
		Elegir("2026", Curricula(new DateTime(2020, 3, 1), new DateTime(2023, 12, 31))).ShouldBeNull();
		Elegir("2026").ShouldBeNull();
	}

	[Fact]
	public void DiasEnCiclo_cuenta_solo_los_dias_del_año_con_los_extremos_incluidos()
	{
		var curricula = Curricula(new DateTime(2024, 12, 31), new DateTime(2026, 1, 2));

		curricula.DiasEnCiclo(CicloLectivo.Crear("2023")).ShouldBe(0);
		curricula.DiasEnCiclo(CicloLectivo.Crear("2024")).ShouldBe(1);
		curricula.DiasEnCiclo(CicloLectivo.Crear("2025")).ShouldBe(365);
		curricula.DiasEnCiclo(CicloLectivo.Crear("2026")).ShouldBe(2);
		curricula.DiasEnCiclo(CicloLectivo.Crear("2027")).ShouldBe(0);
	}
}
