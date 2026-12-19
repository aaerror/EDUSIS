using Core.ServicioLicencias;
using Domain.Licencias;
using Shouldly;
using WPF_Desktop.ViewModels.Docentes.Licencias;
using Xunit;

namespace WPF_Desktop.UnitTests.ViewModels;

/// <summary>
/// Vista previa de la fecha de fin del formulario de licencia: tiene que hacer la misma cuenta que
/// el dominio, en días corridos o hábiles según el artículo. 2026-03-06 es viernes.
/// </summary>
public class LicenciaViewModelTests
{
	private static readonly DateTime Viernes = new(2026, 3, 6);

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void En_dias_corridos_la_fecha_de_fin_es_inicio_mas_dias_menos_uno()
	{
		var viewModel = new LicenciaViewModel { Articulo = nameof(Articulo.AtencionDeFamiliar), FechaInicio = Viernes };

		viewModel.Dias = 3;

		viewModel.FechaFin.ShouldBe(new DateTime(2026, 3, 8));
		viewModel.ReferenciaLegal.ShouldEndWith("hasta 10 días corridos");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Por_examen_la_fecha_de_fin_saltea_el_fin_de_semana()
	{
		var viewModel = new LicenciaViewModel { Articulo = nameof(Articulo.Examen), FechaInicio = Viernes };

		viewModel.Dias = 3;

		viewModel.FechaFin.ShouldBe(new DateTime(2026, 3, 10));
		viewModel.ReferenciaLegal.ShouldEndWith("hasta 15 días hábiles");
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Cambiar_el_articulo_recalcula_la_fecha_de_fin_con_su_computo()
	{
		var viewModel = new LicenciaViewModel { Articulo = nameof(Articulo.AtencionDeFamiliar), FechaInicio = Viernes, Dias = 3 };

		viewModel.Articulo = nameof(Articulo.Examen);

		viewModel.FechaFin.ShouldBe(new DateTime(2026, 3, 10));
	}

	[Fact]
	[Trait("Categoria", "Unidad")]
	public void A_un_suplente_le_propone_los_dias_de_su_regimen()
	{
		var viewModel = new LicenciaViewModel { Regimen = RegimenesDeLicencia.Suplente };

		viewModel.Articulo = nameof(Articulo.MatrimonioPropio);

		viewModel.Dias.ShouldBe(6);
		viewModel.ReferenciaLegal.ShouldContain("Ley 9018");
	}

	/// <summary>El tope se propone, pero se pueden pedir menos días.</summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Por_matrimonio_propone_el_tope_y_deja_pedir_menos_dias()
	{
		var viewModel = new LicenciaViewModel { Articulo = nameof(Articulo.MatrimonioPropio), FechaInicio = Viernes };
		viewModel.Dias.ShouldBe(15);
		viewModel.TieneDiasFijos.ShouldBeFalse();

		viewModel.Dias = 10;

		viewModel.FechaFin.ShouldBe(Viernes.AddDays(9));
		viewModel.ReferenciaLegal.ShouldEndWith("hasta 15 días corridos");
	}

	/// <summary>El régimen llega de Core después de que el usuario ya eligió el artículo.</summary>
	[Fact]
	[Trait("Categoria", "Unidad")]
	public void Si_el_regimen_llega_despues_del_articulo_vuelve_a_proponer_los_dias()
	{
		var viewModel = new LicenciaViewModel { Articulo = nameof(Articulo.MatrimonioPropio) };
		viewModel.Dias.ShouldBe(15);

		viewModel.Regimen = RegimenesDeLicencia.Suplente;

		viewModel.Dias.ShouldBe(6);
	}
}
