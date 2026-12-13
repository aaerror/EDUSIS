using Domain.Docentes.Exceptions;
using Domain.Docentes.Puestos;
using Domain.Personas;
using EDUSIS.TestSupport;
using EDUSIS.TestSupport.Builders;
using Shouldly;
using Xunit;

namespace Domain.UnitTests.Docentes;

/// <summary>
/// Baja, reactivación, corrección de identidad y aptitud para cargos de <see cref="Domain.Docentes.Docente"/>.
/// </summary>
[Trait("Categoria", Categorias.Unidad)]
public class CicloDeVidaDelDocenteTests
{
	#region Desafectar
	/// <remarks>
	/// Regresión: la baja dejaba los cargos activos y el docente seguía figurando como preceptor o
	/// profesor disponible.
	/// </remarks>
	[Fact]
	public void Desafectar_rescinde_los_puestos_activos_y_elimina_los_pendientes()
	{
		var docente = new DocenteBuilder()
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today)
			.ConPuesto(nameof(Posicion.Preceptor), nameof(EstadoPuesto.Pendiente), DateTime.Today.AddDays(5))
			.Build();

		docente.Desafectar();

		var puesto = docente.Puestos.ShouldHaveSingleItem();
		puesto.Posicion.ShouldBe(Posicion.Profesor);
		puesto.Estado.ShouldBe(EstadoPuesto.Inactivo);
		puesto.Periodo.FechaFin.ShouldBe(DateTime.Today);
		docente.Activo.ShouldBeFalse();
	}
	#endregion

	#region Estado
	/// <remarks>
	/// <c>Activo</c> se deriva de <c>Periodo</c>: no hay un campo aparte que pueda desalinearse de
	/// la fecha de baja.
	/// </remarks>
	[Fact]
	public void El_estado_sigue_a_la_fecha_de_baja_en_el_alta_la_baja_y_la_reactivacion()
	{
		var docente = new DocenteBuilder().Build();
		docente.Activo.ShouldBeTrue();
		docente.Periodo.FechaFin.ShouldBeNull();

		docente.Desafectar();
		docente.Activo.ShouldBeFalse();
		docente.Periodo.FechaFin.ShouldBe(DateTime.Today);

		docente.Reactivar();
		docente.Activo.ShouldBeTrue();
		docente.Periodo.FechaFin.ShouldBeNull();
	}
	#endregion

	#region Eliminar
	[Fact]
	public void ValidarSePuedeEliminar_sin_designaciones_vigentes_no_lanza()
	{
		var docente = new DocenteBuilder().Build();

		Should.NotThrow(() => docente.ValidarSePuedeEliminar(0));
	}

	[Theory]
	[InlineData(1)]
	[InlineData(4)]
	public void ValidarSePuedeEliminar_con_designaciones_vigentes_lanza_DocenteConDesignacionesVigentesException(int vigentes)
	{
		var docente = new DocenteBuilder().Build();

		Should.Throw<DocenteConDesignacionesVigentesException>(() => docente.ValidarSePuedeEliminar(vigentes));
	}
	#endregion

	#region Reactivar
	/// <remarks>
	/// Regresión: la baja era de un solo sentido y un desafectado por error sólo se recuperaba
	/// eliminando el legajo.
	/// </remarks>
	[Fact]
	public void Reactivar_reabre_el_legajo_con_su_alta_original_y_sin_baja()
	{
		var alta = DateTime.Today.AddYears(-3);
		var docente = new DocenteBuilder().ConFechaAlta(alta).Build();
		docente.Desafectar();

		docente.Reactivar();

		docente.Activo.ShouldBeTrue();
		docente.Periodo.FechaInicio.ShouldBe(alta);
		docente.Periodo.FechaFin.ShouldBeNull();
	}

	[Fact]
	public void Reactivar_un_docente_activo_lanza_DocenteActivoException()
	{
		var docente = new DocenteBuilder().Build();

		Should.Throw<DocenteActivoException>(() => docente.Reactivar());
	}

	/// <remarks>
	/// La reactivación vuelve a exigir la edad laboral del alta: el docente pudo llegar a la edad
	/// jubilatoria estando de baja. La edad se fuerza por reflexión sobre los datos personales,
	/// como los rehidrataría EF.
	/// </remarks>
	[Fact]
	public void Reactivar_a_un_docente_en_edad_jubilatoria_lanza_DocenteEnEdadJubilatoriaException()
	{
		var docente = new DocenteBuilder().Build();
		docente.Desafectar();
		var jubilable = new DatosPersonalesBuilder().ConSexo(Sexo.Femenino).ConEdad(61).Build();
		typeof(Persona).GetProperty(nameof(Persona.DatosPersonales))!.SetValue(docente, jubilable);

		Should.Throw<DocenteEnEdadJubilatoriaException>(() => docente.Reactivar());
	}
	#endregion

	#region Aptitud para cargos de otros agregados
	[Fact]
	public void Un_docente_sin_puesto_de_Profesor_en_ejercicio_no_puede_designarse_en_una_catedra()
	{
		var docente = new DocenteBuilder()
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Pendiente), DateTime.Today.AddDays(3))
			.Build();

		Should.Throw<DocenteSinCargoDeProfesorException>(() => docente.ValidarPuedeSerDesignadoEnCatedra());
	}

	[Fact]
	public void Un_docente_desafectado_no_puede_designarse_en_una_catedra()
	{
		var docente = new DocenteBuilder()
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today)
			.Build();
		docente.Desafectar();

		Should.Throw<DocenteInactivoException>(() => docente.ValidarPuedeSerDesignadoEnCatedra());
	}

	[Fact]
	public void Un_docente_con_puesto_de_Profesor_en_ejercicio_puede_designarse_en_una_catedra()
	{
		var docente = new DocenteBuilder()
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today)
			.Build();

		Should.NotThrow(() => docente.ValidarPuedeSerDesignadoEnCatedra());
	}

	[Fact]
	public void Un_docente_sin_puesto_de_Preceptor_en_ejercicio_no_puede_quedar_a_cargo_de_una_division()
	{
		var docente = new DocenteBuilder()
			.ConPuesto(nameof(Posicion.Profesor), nameof(EstadoPuesto.Activo), DateTime.Today)
			.Build();

		Should.Throw<DocenteSinCargoDePreceptorException>(() => docente.ValidarPuedeSerPreceptor());
	}
	#endregion

	#region Corrección de identificación
	/// <remarks>
	/// Regresión: legajo, CUIL y documento no tenían mutador y un error de tipeo del alta sólo se
	/// arreglaba eliminando el legajo.
	/// </remarks>
	[Fact]
	public void CorregirIdentificacion_cambia_legajo_cuil_y_documento()
	{
		var docente = new DocenteBuilder().Build();

		docente.CorregirIdentificacion("123456", "27-30111223-3", "30111223");

		docente.Legajo.ShouldBe("123456");
		docente.CUIL.ShouldBe("27301112233");
		docente.DatosPersonales.Documento.ShouldBe("30111223");
	}

	[Fact]
	public void CorregirIdentificacion_con_un_legajo_invalido_no_cambia_nada()
	{
		var docente = new DocenteBuilder().Build();
		var cuil = docente.CUIL;
		var documento = docente.DatosPersonales.Documento;

		Should.Throw<LegajoDocenteInvalidoException>(() => docente.CorregirIdentificacion("12", "27301112233", "30111223"));

		docente.CUIL.ShouldBe(cuil);
		docente.DatosPersonales.Documento.ShouldBe(documento);
	}

	/// <remarks>
	/// Corregir sólo el documento deja el CUIL viejo, cuyo cuerpo ya no coincide: se rechaza sin
	/// tocar nada, porque los dos van juntos.
	/// </remarks>
	[Fact]
	public void CorregirIdentificacion_con_un_cuil_de_otro_documento_no_cambia_nada()
	{
		var docente = new DocenteBuilder().Build();
		var legajo = docente.Legajo;
		var cuil = docente.CUIL;
		var documento = docente.DatosPersonales.Documento;

		Should.Throw<CuilNoCorrespondeAlDocumentoException>(() => docente.CorregirIdentificacion("123456", cuil, "30111223"));

		docente.Legajo.ShouldBe(legajo);
		docente.CUIL.ShouldBe(cuil);
		docente.DatosPersonales.Documento.ShouldBe(documento);
	}

	/// <remarks>
	/// Regresión: el bloque de datos personales del perfil pasaba por CambiarSexo, que rechaza el
	/// guardado si el sexo no cambia; corregir sólo el apellido era imposible.
	/// </remarks>
	[Fact]
	public void CorregirNombreYSexo_corrige_el_apellido_sin_exigir_que_cambie_el_sexo()
	{
		var docente = new DocenteBuilder().Build();
		var sexo = docente.DatosPersonales.Sexo.ToString();

		docente.CorregirNombreYSexo("Pérez", "Ana", sexo);

		docente.DatosPersonales.Apellido.ShouldBe("Pérez");
		docente.DatosPersonales.Sexo.ToString().ShouldBe(sexo);
	}
	#endregion
}
