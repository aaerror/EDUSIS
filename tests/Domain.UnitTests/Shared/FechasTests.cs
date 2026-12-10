using Domain.Shared;
using EDUSIS.TestSupport;
using Shouldly;
using System.Globalization;
using Xunit;

namespace Domain.UnitTests.Shared;

/// <summary>
/// Los dos formatos de fecha del sistema, independientes de la cultura de la máquina.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class FechasTests
{
	private static readonly DateTime DiezDeDiciembre = new(2026, 12, 10);

	[Fact]
	public void El_formato_corto_es_dia_mes_y_anio_con_ceros() =>
		new DateTime(2026, 3, 1).EnFormatoCorto().ShouldBe("01/03/2026");

	[Fact]
	public void El_formato_largo_lleva_el_dia_de_la_semana_y_el_mes_en_palabras() =>
		DiezDeDiciembre.EnFormatoLargo().ShouldBe("jueves, 10 de diciembre de 2026");

	[Fact]
	public void El_formato_largo_no_pone_cero_al_dia() =>
		new DateTime(2026, 3, 1).EnFormatoLargo().ShouldBe("domingo, 1 de marzo de 2026");

	/// <summary>
	/// El caso que motiva la cultura explícita: en una máquina en inglés, <c>ToString("D")</c> daba
	/// "Thursday, December 10, 2026". Se fija la cultura del hilo y se restaura.
	/// </summary>
	[Theory]
	[InlineData("en-US")]
	[InlineData("de-DE")]
	public void No_depende_de_la_cultura_de_la_maquina(string culturaDeLaMaquina)
	{
		var original = CultureInfo.CurrentCulture;

		try
		{
			CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culturaDeLaMaquina);

			DiezDeDiciembre.EnFormatoCorto().ShouldBe("10/12/2026");
			DiezDeDiciembre.EnFormatoLargo().ShouldBe("jueves, 10 de diciembre de 2026");
		}
		finally
		{
			CultureInfo.CurrentCulture = original;
		}
	}
}
