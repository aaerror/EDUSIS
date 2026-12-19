namespace Domain.Licencias;

/// <summary>
/// Cómo limita la norma la duración de una licencia.
/// </summary>
public enum TipoDePlazo
{
	/// <summary>La norma fija los días: la licencia dura exactamente eso.</summary>
	Fijo,

	/// <summary>La norma fija un tope: la licencia dura hasta esos días.</summary>
	Maximo,

	/// <summary>La norma no fija duración: admite cualquier cantidad de días o ninguna fecha de fin.</summary>
	Abierto
}

/// <summary>
/// Plazo que la normativa asigna a cada <see cref="Articulo"/> según el <see cref="Regimen"/>, con su
/// denominación y su norma de origen.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Dias"/> limita cada licencia. Los topes que suman las demás licencias del docente
/// (<see cref="TopeAnual"/> y el acumulado de largo tratamiento) los controla
/// <see cref="TopesDeLicencia"/>.
/// </para>
/// <para>
/// El <see cref="Grupo"/> fija el comportamiento común de la familia del artículo (quién resuelve,
/// si el régimen de suplentes la recorta); el artículo, sus días y su norma.
/// </para>
/// <para>
/// Los días se cuentan corridos (Ley 4356, art. 25) salvo los de examen, que son hábiles (art. 15):
/// el <see cref="Computo"/> de cada artículo decide cómo se cuentan y dónde termina el período.
/// </para>
/// </remarks>
/// <param name="Computo">Qué días cuenta la norma: corridos salvo indicación del artículo.</param>
/// <param name="TopeAnual">
/// Días que el docente puede tomar por este artículo en un año calendario, sumando todas sus
/// licencias. Nulo si la norma no fija tope anual. Lo controla <see cref="TopesDeLicencia"/>.
/// </param>
public sealed record PlazoLegal(GrupoDeLicencia Grupo, TipoDePlazo Tipo, int Dias, string Denominacion, string Norma, Computo Computo = Computo.Corridos, int? TopeAnual = null)
{
	/// <summary>Si la licencia puede quedar sin fecha de fin.</summary>
	public bool AdmiteIndefinida =>
		Tipo == TipoDePlazo.Abierto;

	/// <summary>La decide sólo Secretaría Académica (ver <see cref="GruposDeLicencia.EsDeResolucionAcademica"/>).</summary>
	public bool ResolucionAcademica =>
		Grupo.EsDeResolucionAcademica();

	/// <summary>
	/// Si al elegir el artículo conviene proponer su tope: matrimonio y fallecimiento suelen tomarse
	/// completos, pero la norma dice "hasta" (Ley 4356, arts. 14 y 21) y se pueden pedir menos días.
	/// </summary>
	public bool ProponeElTope =>
		Tipo == TipoDePlazo.Fijo || Grupo == GrupoDeLicencia.Acontecimiento;

	/// <summary>Días de licencia entre las dos fechas, ambas incluidas, según el cómputo del artículo.</summary>
	public int DiasEntre(DateTime inicio, DateTime fin) =>
		Computo.Contar(inicio, fin);

	/// <summary>Último día de una licencia de <paramref name="dias"/> días que empieza en <paramref name="inicio"/>.</summary>
	public DateTime UltimoDia(DateTime inicio, int dias) =>
		Computo.UltimoDia(inicio, dias);

	// TODO: plazos tomados de la cartilla de Salud Laboral de UEPC; falta contrastarlos con el texto oficial de la Ley 4356, el Decreto 1405/95 y la Ley 9905.
	public static PlazoLegal De(Articulo articulo, Regimen regimen = Regimen.General) =>
		regimen == Regimen.Suplente && DeSuplente(articulo) is { } plazo
			? plazo
			: General(articulo);

	private static PlazoLegal General(Articulo articulo) => articulo switch
	{
		Articulo.EnfermedadCortoTratamiento => new(GrupoDeLicencia.Salud, TipoDePlazo.Maximo, 60, "Enfermedad de corto tratamiento", "Ley 4356, art. 3", TopeAnual: 60),
		Articulo.EnfermedadLargoTratamiento => new(GrupoDeLicencia.Salud, TipoDePlazo.Maximo, 730, "Enfermedad de largo tratamiento", "Ley 4356, art. 3"),
		Articulo.AccidenteDeTrabajo => new(GrupoDeLicencia.Salud, TipoDePlazo.Abierto, 0, "Accidente de trabajo", "Ley nacional 24557"),
		Articulo.AtencionDeFamiliar => new(GrupoDeLicencia.CuidadoFamiliar, TipoDePlazo.Maximo, 10, "Atención de familiar a cargo", "Ley 4356, art. 13", TopeAnual: 10),
		Articulo.MatrimonioPropio => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 15, "Matrimonio", "Ley 4356, art. 14 inc. a"),
		Articulo.MatrimonioDeHijo => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 2, "Matrimonio de hijo", "Ley 4356, art. 14 inc. b"),
		Articulo.FallecimientoDeFamiliarDirecto => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 12, "Fallecimiento de cónyuge, padre, madre o hijo", "Ley 4356, art. 14 inc. c"),
		Articulo.FallecimientoDeHermanoOSuegro => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 6, "Fallecimiento de hermano o suegro", "Ley 4356, art. 14 inc. d"),
		// "Hasta quince días hábiles anuales, continuos o discontinuos".
		Articulo.Examen => new(GrupoDeLicencia.Academica, TipoDePlazo.Maximo, 15, "Examen", "Ley 4356, art. 15", Computo: Computo.Habiles, TopeAnual: 15),
		Articulo.EstudioEncomendado => new(GrupoDeLicencia.Academica, TipoDePlazo.Abierto, 0, "Estudio encomendado por el Gobierno", "Ley 4356, art. 16"),
		Articulo.OtrasCausas => new(GrupoDeLicencia.Academica, TipoDePlazo.Abierto, 0, "Otras causas", "Ley 4356, art. 19"),
		// 180 días en general; 280 por parto múltiple o hijo con discapacidad o enfermedad grave.
		Articulo.Maternidad => new(GrupoDeLicencia.Parentalidad, TipoDePlazo.Maximo, 280, "Maternidad", "Ley 9905"),
		Articulo.InterrupcionDelEmbarazo => new(GrupoDeLicencia.Parentalidad, TipoDePlazo.Fijo, 40, "Interrupción del embarazo", "Ley 9905"),
		// 8 días si convive con la madre, 2 si no; 14 por parto múltiple o hijo con discapacidad.
		Articulo.Paternidad => new(GrupoDeLicencia.Parentalidad, TipoDePlazo.Maximo, 14, "Paternidad", "Ley 9905"),
		// 100 días en general; 200 por adopción múltiple o de un niño con discapacidad.
		Articulo.Adopcion => new(GrupoDeLicencia.Parentalidad, TipoDePlazo.Maximo, 200, "Adopción", "Ley 9905"),
		Articulo.Deportiva => new(GrupoDeLicencia.Deportiva, TipoDePlazo.Maximo, 60, "Deportiva", "Ley nacional 20596, art. 6"),
		_ => throw new ArgumentOutOfRangeException(nameof(articulo), articulo, "El artículo de licencia no tiene plazo legal asignado.")
	};

	/// <summary>
	/// Plazos de la Ley 9018 para quien revista sólo como suplente; nulo si el artículo se rige por
	/// el régimen general. Sólo recorta las familias <see cref="GrupoDeLicencia.Salud"/> (enfermedad)
	/// y <see cref="GrupoDeLicencia.Acontecimiento"/> (matrimonio propio y fallecimiento).
	/// </summary>
	/// <remarks>
	/// Los 30 días de enfermedad son un tope anual que suman corto y largo tratamiento juntos (lo
	/// controla <see cref="TopesDeLicencia"/>): el suplente no accede al acumulado de 730 días.
	/// </remarks>
	private static PlazoLegal? DeSuplente(Articulo articulo) => articulo switch
	{
		Articulo.EnfermedadCortoTratamiento => new(GrupoDeLicencia.Salud, TipoDePlazo.Maximo, TopeDeEnfermedadDeSuplente, "Enfermedad de corto tratamiento", NORMA_DE_SUPLENTES, TopeAnual: TopeDeEnfermedadDeSuplente),
		Articulo.EnfermedadLargoTratamiento => new(GrupoDeLicencia.Salud, TipoDePlazo.Maximo, TopeDeEnfermedadDeSuplente, "Enfermedad de largo tratamiento", NORMA_DE_SUPLENTES, TopeAnual: TopeDeEnfermedadDeSuplente),
		Articulo.MatrimonioPropio => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 6, "Matrimonio", NORMA_DE_SUPLENTES),
		Articulo.FallecimientoDeFamiliarDirecto => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 8, "Fallecimiento de cónyuge, padre, madre o hijo", NORMA_DE_SUPLENTES),
		Articulo.FallecimientoDeHermanoOSuegro => new(GrupoDeLicencia.Acontecimiento, TipoDePlazo.Maximo, 3, "Fallecimiento de hermano o suegro", NORMA_DE_SUPLENTES),
		_ => null
	};

	private const string NORMA_DE_SUPLENTES = "Ley 9018 (suplentes)";

	/// <summary>Días de enfermedad por año para suplentes, sumando corto y largo tratamiento.</summary>
	public const int TopeDeEnfermedadDeSuplente = 30;
}
