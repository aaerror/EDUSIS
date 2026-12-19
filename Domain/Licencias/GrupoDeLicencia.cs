namespace Domain.Licencias;

/// <summary>
/// Familia de artículos que comparten comportamiento: cómo se resuelven, cómo los limita la norma y
/// si el régimen de suplentes los recorta.
/// </summary>
/// <remarks>
/// Agrupa por comportamiento y no por norma: mientras los plazos de cada artículo no estén
/// contrastados con el texto oficial, la familia fija una conducta coherente para todos sus miembros
/// y un plazo corregido se cambia en un solo artículo sin alterar cómo se trata.
/// </remarks>
public enum GrupoDeLicencia
{
	/// <summary>
	/// Enfermedad de corto y largo tratamiento, y accidente de trabajo. Plazo máximo o abierto, días
	/// corridos. Para suplentes, corto y largo tratamiento comparten un único tope anual.
	/// </summary>
	Salud,

	/// <summary>Atención de familiar a cargo. Plazo máximo con tope anual, días corridos.</summary>
	CuidadoFamiliar,

	/// <summary>
	/// Maternidad, interrupción del embarazo, paternidad y adopción (Ley 9905). Igual para todo el
	/// personal: el régimen de suplentes no los recorta.
	/// </summary>
	Parentalidad,

	/// <summary>
	/// Matrimonio y fallecimiento. Plazo máximo en días corridos. Para suplentes, menos días.
	/// </summary>
	Acontecimiento,

	/// <summary>
	/// Examen, estudio encomendado y otras causas: las decide sólo Secretaría Académica.
	/// </summary>
	Academica,

	/// <summary>Licencia deportiva (Ley nacional 20596). Plazo máximo, días corridos.</summary>
	Deportiva
}

public static class GruposDeLicencia
{
	/// <summary>
	/// La licencia la decide (aprueba o rechaza) sólo Secretaría Académica. El resto lo deciden
	/// Dirección o Secretaría Académica. Decisión de negocio de la institución, no de la norma; el
	/// dominio sólo clasifica y <c>Core</c> traduce la clasificación a permiso.
	/// </summary>
	public static bool EsDeResolucionAcademica(this GrupoDeLicencia grupo) =>
		grupo == GrupoDeLicencia.Academica;
}
