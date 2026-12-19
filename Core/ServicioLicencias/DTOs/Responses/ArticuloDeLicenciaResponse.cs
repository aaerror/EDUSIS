namespace Core.ServicioLicencias.DTOs.Responses;

/// <summary>
/// Un artículo de licencia con su plazo legal, como lo necesita la pantalla para elegirlo y explicarlo.
/// </summary>
/// <param name="Articulo">Nombre del artículo: el valor que viaja en los requests.</param>
/// <param name="Unidad">"días corridos" o "días hábiles", según cuente la norma.</param>
/// <param name="ResolucionAcademica">Si la aprueba o rechaza sólo Secretaría Académica.</param>
/// <param name="ProponeElTope">Si al elegirlo se proponen los días del tope, editables salvo en plazo fijo.</param>
public sealed record ArticuloDeLicenciaResponse(
	string Articulo,
	string Denominacion,
	string Norma,
	bool PlazoFijo,
	bool PlazoMaximo,
	int Dias,
	string Unidad,
	bool AdmiteIndefinida,
	bool ResolucionAcademica,
	bool ProponeElTope)
{
	/// <summary>Lo que anuncia un lector de pantalla al recorrer el selector de artículos.</summary>
	public override string ToString() =>
		Denominacion;
}
