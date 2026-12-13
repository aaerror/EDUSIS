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
/// Plazo que la normativa asigna a cada <see cref="Articulo"/>, con su denominación y su norma de origen.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Dias"/> limita cada licencia. Los topes que suman las demás licencias del docente
/// (<see cref="TopeAnual"/> y el acumulado de largo tratamiento) los controla
/// <see cref="TopesDeLicencia"/>. Los topes distintos para suplentes (Ley 9018) dependen de la
/// situación de revista, que vive en <c>Catedras</c>, y no se controlan.
/// </para>
/// <para>
/// Los días se cuentan corridos (Ley 4356, art. 25) salvo los de examen, que son hábiles (art. 15):
/// el <see cref="Computo"/> de cada artículo decide cómo se cuentan y dónde termina el período.
/// </para>
/// </remarks>
/// <param name="ResolucionAcademica">
/// La licencia la decide (aprueba o rechaza) sólo Secretaría Académica: exámenes, estudio
/// encomendado y otras causas. El resto lo deciden Dirección o Secretaría Académica. Decisión de
/// negocio de la institución, no de la norma; el dominio sólo clasifica y <c>Core</c> traduce la
/// clasificación a permiso.
/// </param>
/// <param name="Computo">Qué días cuenta la norma: corridos salvo indicación del artículo.</param>
/// <param name="TopeAnual">
/// Días que el docente puede tomar por este artículo en un año calendario, sumando todas sus
/// licencias. Nulo si la norma no fija tope anual. Lo controla <see cref="TopesDeLicencia"/>.
/// </param>
public sealed record PlazoLegal(TipoDePlazo Tipo, int Dias, string Denominacion, string Norma, bool ResolucionAcademica = false, Computo Computo = Computo.Corridos, int? TopeAnual = null)
{
	/// <summary>Si la licencia puede quedar sin fecha de fin.</summary>
	public bool AdmiteIndefinida =>
		Tipo == TipoDePlazo.Abierto;

	/// <summary>Días de licencia entre las dos fechas, ambas incluidas, según el cómputo del artículo.</summary>
	public int DiasEntre(DateTime inicio, DateTime fin) =>
		Computo.Contar(inicio, fin);

	/// <summary>Último día de una licencia de <paramref name="dias"/> días que empieza en <paramref name="inicio"/>.</summary>
	public DateTime UltimoDia(DateTime inicio, int dias) =>
		Computo.UltimoDia(inicio, dias);

	// TODO: plazos tomados de la cartilla de Salud Laboral de UEPC; falta contrastarlos con el texto oficial de la Ley 4356, el Decreto 1405/95 y la Ley 9905.
	public static PlazoLegal De(Articulo articulo) => articulo switch
	{
		Articulo.EnfermedadCortoTratamiento => new(TipoDePlazo.Maximo, 60, "Enfermedad de corto tratamiento", "Ley 4356, art. 3", TopeAnual: 60),
		Articulo.EnfermedadLargoTratamiento => new(TipoDePlazo.Maximo, 730, "Enfermedad de largo tratamiento", "Ley 4356, art. 3"),
		Articulo.AtencionDeFamiliar => new(TipoDePlazo.Maximo, 10, "Atención de familiar a cargo", "Ley 4356, art. 13", TopeAnual: 10),
		Articulo.MatrimonioPropio => new(TipoDePlazo.Fijo, 15, "Matrimonio", "Ley 4356, art. 14 inc. a"),
		Articulo.MatrimonioDeHijo => new(TipoDePlazo.Fijo, 2, "Matrimonio de hijo", "Ley 4356, art. 14 inc. b"),
		Articulo.FallecimientoDeFamiliarDirecto => new(TipoDePlazo.Fijo, 12, "Fallecimiento de cónyuge, padre, madre o hijo", "Ley 4356, art. 14 inc. c"),
		Articulo.FallecimientoDeHermanoOSuegro => new(TipoDePlazo.Fijo, 6, "Fallecimiento de hermano o suegro", "Ley 4356, art. 14 inc. d"),
		// "Hasta quince días hábiles anuales, continuos o discontinuos".
		Articulo.Examen => new(TipoDePlazo.Maximo, 15, "Examen", "Ley 4356, art. 15", ResolucionAcademica: true, Computo: Computo.Habiles, TopeAnual: 15),
		Articulo.EstudioEncomendado => new(TipoDePlazo.Abierto, 0, "Estudio encomendado por el Gobierno", "Ley 4356, art. 16", ResolucionAcademica: true),
		Articulo.OtrasCausas => new(TipoDePlazo.Abierto, 0, "Otras causas", "Ley 4356, art. 19", ResolucionAcademica: true),
		// 180 días en general; 280 por parto múltiple o hijo con discapacidad o enfermedad grave.
		Articulo.Maternidad => new(TipoDePlazo.Maximo, 280, "Maternidad", "Ley 9905"),
		Articulo.InterrupcionDelEmbarazo => new(TipoDePlazo.Fijo, 40, "Interrupción del embarazo", "Ley 9905"),
		// 8 días si convive con la madre, 2 si no; 14 por parto múltiple o hijo con discapacidad.
		Articulo.Paternidad => new(TipoDePlazo.Maximo, 14, "Paternidad", "Ley 9905"),
		// 100 días en general; 200 por adopción múltiple o de un niño con discapacidad.
		Articulo.Adopcion => new(TipoDePlazo.Maximo, 200, "Adopción", "Ley 9905"),
		Articulo.Deportiva => new(TipoDePlazo.Maximo, 60, "Deportiva", "Ley nacional 20596, art. 6"),
		Articulo.AccidenteDeTrabajo => new(TipoDePlazo.Abierto, 0, "Accidente de trabajo", "Ley nacional 24557"),
		_ => throw new ArgumentOutOfRangeException(nameof(articulo), articulo, "El artículo de licencia no tiene plazo legal asignado.")
	};
}
