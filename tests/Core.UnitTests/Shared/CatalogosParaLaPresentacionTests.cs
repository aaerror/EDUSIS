using Core.ServicioCursos;
using Core.ServicioLicencias;
using Core.Shared.Catalogos;
using Domain.Cursos.Exceptions;
using Domain.Licencias;
using Domain.Personas;
using EDUSIS.TestSupport;
using Shouldly;
using Xunit;

namespace Core.UnitTests.Shared;

/// <summary>
/// Lo que <c>Core</c> publica para que la presentación no referencie <c>Domain</c>: catálogos de
/// enumerados como texto, plazos de licencia y encuadre etario. Todo sale del dominio; estas
/// pruebas fijan que la traducción no pierda ni invente nada.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class CatalogosParaLaPresentacionTests
{
	#region Catalogo
	[Fact]
	public void Cada_catalogo_son_los_nombres_del_enumerado_en_su_orden()
	{
		Catalogo.Sexos.ShouldBe(Enum.GetNames<Sexo>());
		Catalogo.Grados.First().ShouldBe("Primero");
	}

	[Theory]
	[InlineData("Tercero", "3° Año")]
	[InlineData("NoEsUnGrado", "")]
	[InlineData(null, "")]
	public void DescribirGrado_lee_la_descripcion_del_enumerado_y_no_lanza(string? grado, string esperado)
	{
		Catalogo.DescribirGrado(grado).ShouldBe(esperado);
	}

	[Fact]
	public void Los_dias_de_clase_son_de_lunes_a_viernes()
	{
		Catalogo.DiasDeClase.ShouldBe(new[] { "Lunes", "Martes", "Miercoles", "Jueves", "Viernes" });
	}
	#endregion

	#region ArticulosDeLicencia
	[Fact]
	public void Hay_un_articulo_por_cada_valor_y_con_el_plazo_del_dominio()
	{
		ArticulosDeLicencia.Todos.Count.ShouldBe(Enum.GetValues<Articulo>().Length);

		foreach (var articulo in Enum.GetValues<Articulo>())
		{
			var plazo = PlazoLegal.De(articulo);
			var publicado = ArticulosDeLicencia.De(articulo.ToString()).ShouldNotBeNull();

			publicado.Denominacion.ShouldBe(plazo.Denominacion);
			publicado.Dias.ShouldBe(plazo.Dias);
			publicado.PlazoFijo.ShouldBe(plazo.Tipo == TipoDePlazo.Fijo);
			publicado.PlazoMaximo.ShouldBe(plazo.Tipo == TipoDePlazo.Maximo);
			publicado.AdmiteIndefinida.ShouldBe(plazo.AdmiteIndefinida);
			publicado.ResolucionAcademica.ShouldBe(plazo.ResolucionAcademica);
			publicado.ProponeElTope.ShouldBe(plazo.ProponeElTope);
			publicado.Unidad.ShouldBe(plazo.Computo.Unidad());
		}
	}

	[Fact]
	public void Con_el_regimen_de_suplentes_publica_los_plazos_de_la_Ley_9018()
	{
		var matrimonio = nameof(Articulo.MatrimonioPropio);

		ArticulosDeLicencia.De(matrimonio, RegimenesDeLicencia.Suplente)!.Dias
			.ShouldBe(PlazoLegal.De(Articulo.MatrimonioPropio, Regimen.Suplente).Dias);
		ArticulosDeLicencia.De(matrimonio, RegimenesDeLicencia.General)!.Dias
			.ShouldBe(PlazoLegal.De(Articulo.MatrimonioPropio).Dias);
		ArticulosDeLicencia.De(matrimonio)!.Dias
			.ShouldBe(PlazoLegal.De(Articulo.MatrimonioPropio).Dias);
	}

	[Fact]
	public void UltimoDia_cuenta_como_el_articulo_y_en_corridos_sin_articulo()
	{
		var viernes = new DateTime(2026, 3, 6);

		ArticulosDeLicencia.UltimoDia(nameof(Articulo.Examen), viernes, 2).ShouldBe(new DateTime(2026, 3, 9));
		ArticulosDeLicencia.UltimoDia(nameof(Articulo.AtencionDeFamiliar), viernes, 2).ShouldBe(new DateTime(2026, 3, 7));
		ArticulosDeLicencia.UltimoDia(null, viernes, 2).ShouldBe(new DateTime(2026, 3, 7));
	}
	#endregion

	#region EncuadresEtarios
	[Fact]
	public void Un_alumno_con_la_edad_esperada_esta_encuadrado()
	{
		var esperada = EdadEscolarEsperada("Secundaria", "Primero");
		var nacimiento = DateTime.Today.AddYears(-esperada);

		var encuadre = EncuadresEtarios.Evaluar(nacimiento, "Secundaria", "Primero");

		encuadre.Edad.ShouldBe(esperada);
		encuadre.AniosDeDesvio.ShouldBe(0);
		encuadre.ConSobreedad.ShouldBeFalse();
		encuadre.PorDebajoDeLaEdadEsperada.ShouldBeFalse();
	}

	[Fact]
	public void Un_alumno_muy_mayor_para_el_grado_tiene_sobreedad()
	{
		var esperada = EdadEscolarEsperada("Secundaria", "Primero");

		var encuadre = EncuadresEtarios.Evaluar(DateTime.Today.AddYears(-(esperada + 5)), "Secundaria", "Primero");

		encuadre.AniosDeDesvio.ShouldBe(5);
		encuadre.ConSobreedad.ShouldBeTrue();
	}

	[Fact]
	public void Un_grado_inexistente_lanza_la_excepcion_del_dominio()
	{
		Should.Throw<GradoInexistenteException>(() => EncuadresEtarios.Evaluar(DateTime.Today.AddYears(-12), "Secundaria", "Octavo"));
	}

	private static int EdadEscolarEsperada(string nivel, string grado) =>
		Domain.Cursos.EdadEscolar.EdadEsperada(Domain.Cursos.Curso.ConvertirNivelEducativo(nivel), Domain.Cursos.Curso.ConvertirGrado(grado));
	#endregion
}
