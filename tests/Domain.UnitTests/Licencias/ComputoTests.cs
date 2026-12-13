using Domain.Licencias;
using EDUSIS.TestSupport;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Licencias;

/// <summary>
/// Aritmética de días de <see cref="Computos"/>: corridos (Ley 4356, art. 25) y hábiles de lunes
/// a viernes (art. 15). El 2026-03-06 es viernes.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class ComputoTests
{
	private static readonly DateTime Viernes = new(2026, 3, 6);
	private static readonly DateTime Sabado = new(2026, 3, 7);
	private static readonly DateTime Lunes = new(2026, 3, 9);

	[Theory]
	[InlineData(1, 6)]
	[InlineData(3, 8)]
	public void En_dias_corridos_el_ultimo_dia_es_inicio_mas_dias_menos_uno(int dias, int diaDeMarzo)
	{
		Computo.Corridos.UltimoDia(Viernes, dias).ShouldBe(new DateTime(2026, 3, diaDeMarzo));
	}

	[Theory]
	[InlineData(1, 6)]
	[InlineData(2, 9)]
	[InlineData(3, 10)]
	[InlineData(6, 13)]
	public void En_dias_habiles_el_fin_de_semana_no_consume_dias(int dias, int diaDeMarzo)
	{
		Computo.Habiles.UltimoDia(Viernes, dias).ShouldBe(new DateTime(2026, 3, diaDeMarzo));
	}

	[Fact]
	public void En_dias_habiles_un_inicio_en_fin_de_semana_cuenta_desde_el_lunes()
	{
		Computo.Habiles.UltimoDia(Sabado, 1).ShouldBe(Lunes);
	}

	[Fact]
	public void Contar_en_dias_corridos_incluye_los_dos_extremos()
	{
		Computo.Corridos.Contar(Viernes, Lunes).ShouldBe(4);
	}

	[Fact]
	public void Contar_en_dias_habiles_descuenta_el_fin_de_semana()
	{
		Computo.Habiles.Contar(Viernes, Lunes).ShouldBe(2);
	}

	[Fact]
	public void Contar_con_fin_anterior_al_inicio_da_cero()
	{
		Computo.Habiles.Contar(Lunes, Viernes).ShouldBe(0);
		Computo.Corridos.Contar(Lunes, Viernes).ShouldBe(0);
	}

	[Theory]
	[InlineData(Computo.Corridos)]
	[InlineData(Computo.Habiles)]
	public void Contar_y_UltimoDia_son_inversas(Computo computo)
	{
		for (var dias = 1; dias <= 20; dias++)
		{
			var fin = computo.UltimoDia(Lunes, dias);

			computo.Contar(Lunes, fin).ShouldBe(dias);
		}
	}

	[Fact]
	public void UltimoDia_con_dias_no_positivos_lanza_ArgumentOutOfRangeException()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => Computo.Habiles.UltimoDia(Lunes, 0));
	}
}
