using Domain.Docentes;
using Domain.Personas;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Docentes;

/// <summary>
/// UI-84: los criterios del panel de alertas de Docentes que deciden <see cref="Docente"/> y sus
/// puestos. Las fechas van con <see cref="RelojFijo"/>: la edad y la vigencia dependen de "hoy".
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class AlertasDelDocenteTests
{
	private static readonly DateTime Hoy = new(2026, 6, 15);

	#region Puestos pendientes
	[Fact]
	public void Un_puesto_pendiente_que_inicia_hoy_esta_pendiente_de_activar()
	{
		using var _ = RelojFijo.En(Hoy);
		var puesto = new DocenteBuilder().ConPuesto(fechaInicio: Hoy).Build().Puestos.Single();

		puesto.EstaPendienteDeActivar().ShouldBeTrue();
		puesto.EstaPendienteAFuturo().ShouldBeFalse();
	}

	[Fact]
	public void Un_puesto_pendiente_con_inicio_posterior_a_hoy_esta_pendiente_a_futuro()
	{
		using var _ = RelojFijo.En(Hoy);
		var puesto = new DocenteBuilder().ConPuesto(fechaInicio: Hoy.AddDays(10)).Build().Puestos.Single();

		puesto.EstaPendienteAFuturo().ShouldBeTrue();
		puesto.EstaPendienteDeActivar().ShouldBeFalse();
	}

	[Fact]
	public void Un_puesto_pendiente_a_futuro_pasa_a_pendiente_de_activar_cuando_llega_su_inicio()
	{
		Domain.Docentes.Puestos.Puesto puesto;
		using (RelojFijo.En(Hoy))
		{
			puesto = new DocenteBuilder().ConPuesto(fechaInicio: Hoy.AddDays(10)).Build().Puestos.Single();
		}

		using var _ = RelojFijo.En(Hoy.AddDays(10));

		puesto.EstaPendienteDeActivar().ShouldBeTrue();
	}

	[Fact]
	public void Un_puesto_activo_no_esta_pendiente_de_ningun_modo()
	{
		using var _ = RelojFijo.En(Hoy);
		var puesto = new DocenteBuilder().ConPuesto(estado: "Activo", fechaInicio: Hoy).Build().Puestos.Single();

		puesto.EstaPendienteDeActivar().ShouldBeFalse();
		puesto.EstaPendienteAFuturo().ShouldBeFalse();
	}
	#endregion

	#region Sin puesto
	[Fact]
	public void Un_docente_sin_puestos_no_tiene_puestos()
	{
		using var _ = RelojFijo.En(Hoy);

		new DocenteBuilder().Build().NoTienePuestos().ShouldBeTrue();
	}

	/// <remarks>Un pendiente ya ocupa su posición: lo informa su propia alerta, no "sin puesto".</remarks>
	[Fact]
	public void Un_docente_con_un_puesto_pendiente_tiene_puesto()
	{
		using var _ = RelojFijo.En(Hoy);

		new DocenteBuilder().ConPuesto(fechaInicio: Hoy.AddDays(30)).Build().NoTienePuestos().ShouldBeFalse();
	}

	[Fact]
	public void Un_docente_cuyo_unico_puesto_eventual_ya_vencio_no_tiene_puestos()
	{
		Docente docente;
		using (RelojFijo.En(Hoy))
		{
			docente = new DocenteBuilder().ConPuesto(estado: "Activo", fechaInicio: Hoy, fechaFin: Hoy.AddDays(5)).Build();
		}

		using var _ = RelojFijo.En(Hoy.AddDays(6));

		docente.NoTienePuestos().ShouldBeTrue();
	}
	#endregion

	#region Próximo a jubilarse
	private static Docente DocenteNacido(Sexo sexo, DateTime fechaNacimiento) =>
		new DocenteBuilder()
			.ConDatosPersonales(new DatosPersonalesBuilder().ConSexo(sexo).ConFechaNacimiento(fechaNacimiento))
			.Build();

	[Fact]
	public void Una_docente_que_cumple_60_dentro_de_seis_meses_esta_proxima_a_jubilarse()
	{
		using var _ = RelojFijo.En(Hoy);

		DocenteNacido(Sexo.Femenino, new DateTime(1966, 12, 15)).EstaProximoAJubilarse().ShouldBeTrue();
	}

	[Fact]
	public void Un_docente_que_cumple_65_dentro_de_tres_meses_esta_proximo_a_jubilarse()
	{
		using var _ = RelojFijo.En(Hoy);

		DocenteNacido(Sexo.Masculino, new DateTime(1961, 9, 15)).EstaProximoAJubilarse().ShouldBeTrue();
	}

	/// <remarks>La ventana incluye su último día: cumplir la edad justo dentro de 12 meses cuenta.</remarks>
	[Fact]
	public void Cumplir_la_edad_jubilatoria_dentro_de_exactamente_doce_meses_cuenta_como_proximo()
	{
		using var _ = RelojFijo.En(Hoy);

		DocenteNacido(Sexo.Femenino, new DateTime(1967, 6, 15)).EstaProximoAJubilarse().ShouldBeTrue();
	}

	[Fact]
	public void Cumplir_la_edad_jubilatoria_dentro_de_trece_meses_no_cuenta_como_proximo()
	{
		using var _ = RelojFijo.En(Hoy);

		DocenteNacido(Sexo.Femenino, new DateTime(1967, 7, 15)).EstaProximoAJubilarse().ShouldBeFalse();
	}

	/// <remarks>
	/// A los 61 una mujer ya superó su edad jubilatoria, pero a un varón de 61 le faltan cuatro años:
	/// la edad sola no alcanza, el umbral depende del sexo.
	/// </remarks>
	[Fact]
	public void El_umbral_depende_del_sexo()
	{
		using var _ = RelojFijo.En(Hoy);

		DocenteNacido(Sexo.Masculino, new DateTime(1964, 6, 16)).EstaProximoAJubilarse().ShouldBeFalse();
	}

	/// <remarks>
	/// El alta rechaza a quien ya está en edad jubilatoria, pero un docente dado de alta a los 59
	/// llega a los 60 estando activo: sigue en la alerta, y con más motivo.
	/// </remarks>
	[Fact]
	public void Quien_ya_cumplio_la_edad_jubilatoria_estando_activo_sigue_proximo_a_jubilarse()
	{
		Docente docente;
		using (RelojFijo.En(Hoy))
		{
			docente = DocenteNacido(Sexo.Femenino, new DateTime(1966, 12, 15));
		}

		using var _ = RelojFijo.En(new DateTime(2027, 3, 1));

		docente.EstaProximoAJubilarse().ShouldBeTrue();
	}

	[Fact]
	public void Un_desafectado_no_esta_proximo_a_jubilarse()
	{
		using var _ = RelojFijo.En(Hoy);
		var docente = DocenteNacido(Sexo.Femenino, new DateTime(1966, 12, 15));
		docente.Desafectar();

		docente.EstaProximoAJubilarse().ShouldBeFalse();
	}
	#endregion
}
