using Domain.Licencias;
using Domain.Licencias.Exceptions;
using EDUSIS.TestSupport;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Licencias;

/// <summary>
/// Servicio de dominio <see cref="TopesDeLicencia"/>: topes que suman las licencias del docente.
/// El reloj se fija al final de 2029 para que ningún inicio sea futuro.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public sealed class TopesDeLicenciaTests : IDisposable
{
	private readonly IDisposable _reloj = RelojFijo.En(new DateTime(2029, 12, 31));
	private readonly Guid _docenteID = Guid.NewGuid();

	public void Dispose() => _reloj.Dispose();

	private Licencia Licencia(Articulo articulo, DateTime inicio, int dias, Guid? docenteID = null, Regimen regimen = Regimen.General) =>
		new(docenteID ?? _docenteID, articulo.ToString(), inicio, dias, null, regimen);

	private Licencia DeSuplente(Articulo articulo, DateTime inicio, int dias) =>
		Licencia(articulo, inicio, dias, regimen: Regimen.Suplente);

	#region Tope anual
	[Fact]
	public void Hasta_el_tope_anual_sumando_licencias_se_admite()
	{
		var previa = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 3, 2), 6);
		var nueva = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 9, 1), 4);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { previa }));
	}

	[Fact]
	public void Superar_el_tope_anual_sumando_licencias_lanza_TopeAnualDeLicenciaExcedidoException()
	{
		var previa = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 3, 2), 6);
		var nueva = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 9, 1), 5);

		var ex = Should.Throw<TopeAnualDeLicenciaExcedidoException>(() => TopesDeLicencia.Validar(nueva, new[] { previa }));

		ex.Message.ShouldContain("10 días corridos en 2026");
	}

	[Fact]
	public void El_tope_anual_se_reinicia_con_el_anio_calendario()
	{
		var previa = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 3, 2), 10);
		var nueva = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2027, 3, 1), 10);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { previa }));
	}

	[Fact]
	public void Una_licencia_que_cruza_el_anio_reparte_sus_dias_entre_los_dos()
	{
		var previa = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 3, 2), 7);
		// Del 28/12/2026 al 03/01/2027: 4 días en 2026 y 3 en 2027.
		var nueva = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 12, 28), 7);

		var ex = Should.Throw<TopeAnualDeLicenciaExcedidoException>(() => TopesDeLicencia.Validar(nueva, new[] { previa }));

		ex.Message.ShouldContain("en 2026");
	}

	[Fact]
	public void El_tope_anual_de_examen_se_cuenta_en_dias_habiles()
	{
		// 10 días hábiles son dos semanas; los fines de semana no suman al tope.
		var previa = Licencia(Articulo.Examen, new DateTime(2026, 3, 2), 10);
		var hasta = Licencia(Articulo.Examen, new DateTime(2026, 7, 6), 5);
		var excede = Licencia(Articulo.Examen, new DateTime(2026, 7, 6), 6);

		Should.NotThrow(() => TopesDeLicencia.Validar(hasta, new[] { previa }));
		Should.Throw<TopeAnualDeLicenciaExcedidoException>(() => TopesDeLicencia.Validar(excede, new[] { previa }))
			.Message.ShouldContain("15 días hábiles");
	}

	[Fact]
	public void Una_licencia_rechazada_no_cuenta_para_el_tope()
	{
		var rechazada = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 3, 2), 10);
		rechazada.RechazarLicencia(null);
		var nueva = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 9, 1), 10);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { rechazada }));
	}

	[Fact]
	public void Las_licencias_de_otro_articulo_o_de_otro_docente_no_cuentan()
	{
		var otroArticulo = Licencia(Articulo.EnfermedadCortoTratamiento, new DateTime(2026, 3, 2), 10);
		var otroDocente = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 4, 1), 10, Guid.NewGuid());
		var nueva = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 9, 1), 10);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { otroArticulo, otroDocente }));
	}

	[Fact]
	public void La_licencia_validada_no_se_cuenta_dos_veces_si_viene_en_la_lista()
	{
		var licencia = Licencia(Articulo.AtencionDeFamiliar, new DateTime(2026, 3, 2), 10);

		Should.NotThrow(() => TopesDeLicencia.Validar(licencia, new[] { licencia }));
	}

	[Fact]
	public void Un_articulo_sin_tope_anual_no_se_limita_por_anio()
	{
		var previa = Licencia(Articulo.MatrimonioPropio, new DateTime(2026, 3, 2), 15);
		var nueva = Licencia(Articulo.MatrimonioPropio, new DateTime(2026, 9, 1), 15);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { previa }));
	}
	#endregion

	#region Largo tratamiento
	[Fact]
	public void Superar_730_dias_de_largo_tratamiento_acumulados_lanza_TopeDeLargoTratamientoExcedidoException()
	{
		var previa = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2026, 1, 1), 700);
		var nueva = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2028, 1, 1), 31);

		var ex = Should.Throw<TopeDeLargoTratamientoExcedidoException>(() => TopesDeLicencia.Validar(nueva, new[] { previa }));

		ex.Message.ShouldContain("700 días acumulados");
	}

	[Fact]
	public void Hasta_730_dias_de_largo_tratamiento_acumulados_se_admite()
	{
		var previa = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2026, 1, 1), 700);
		var nueva = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2028, 1, 1), 30);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { previa }));
	}

	[Fact]
	public void Tres_anios_sin_largo_tratamiento_reinician_el_acumulado()
	{
		var previa = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2024, 1, 1), 300);
		// La previa terminó el 26/10/2024: más de tres años antes del 01/11/2027.
		var nueva = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2027, 11, 1), 700);

		Should.NotThrow(() => TopesDeLicencia.Validar(nueva, new[] { previa }));
	}
	#endregion

	#region Régimen de suplentes
	[Fact]
	public void Para_un_suplente_corto_y_largo_tratamiento_suman_al_mismo_tope_anual()
	{
		var corto = DeSuplente(Articulo.EnfermedadCortoTratamiento, new DateTime(2026, 3, 2), 20);
		var largo = DeSuplente(Articulo.EnfermedadLargoTratamiento, new DateTime(2026, 9, 1), 11);

		Should.Throw<TopeAnualDeLicenciaExcedidoException>(() => TopesDeLicencia.Validar(largo, new[] { corto }))
			.Message.ShouldContain("30 días corridos en 2026");
	}

	[Fact]
	public void Para_un_suplente_hasta_30_dias_de_enfermedad_en_el_anio_se_admite()
	{
		var corto = DeSuplente(Articulo.EnfermedadCortoTratamiento, new DateTime(2026, 3, 2), 20);
		var largo = DeSuplente(Articulo.EnfermedadLargoTratamiento, new DateTime(2026, 9, 1), 10);

		Should.NotThrow(() => TopesDeLicencia.Validar(largo, new[] { corto }));
	}

	[Fact]
	public void En_el_regimen_general_corto_y_largo_tratamiento_no_comparten_tope()
	{
		var corto = Licencia(Articulo.EnfermedadCortoTratamiento, new DateTime(2026, 3, 2), 60);
		var largo = Licencia(Articulo.EnfermedadLargoTratamiento, new DateTime(2026, 9, 1), 60);

		Should.NotThrow(() => TopesDeLicencia.Validar(largo, new[] { corto }));
	}

	[Fact]
	public void Para_un_suplente_el_tope_anual_cuenta_tambien_las_licencias_de_cuando_era_titular()
	{
		// El régimen de la licencia que se valida decide el tope: lo que el docente ya tomó cuenta
		// igual, aunque se haya concedido con el régimen general.
		var comoTitular = Licencia(Articulo.EnfermedadCortoTratamiento, new DateTime(2026, 3, 2), 25);
		var comoSuplente = DeSuplente(Articulo.EnfermedadCortoTratamiento, new DateTime(2026, 9, 1), 6);

		Should.Throw<TopeAnualDeLicenciaExcedidoException>(() => TopesDeLicencia.Validar(comoSuplente, new[] { comoTitular }));
	}
	#endregion
}
