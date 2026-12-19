using Core.ServicioLicencias.DTOs.Responses;
using Domain.Licencias;

namespace Core.ServicioLicencias;

/// <summary>
/// Catálogo de artículos de licencia con su plazo legal, y la cuenta de la fecha de fin, para que la
/// pantalla los muestre y anticipe el período sin referenciar <c>Domain</c>.
/// </summary>
/// <remarks>
/// Todo sale de <see cref="PlazoLegal"/>: acá no se declara ningún plazo. Es estático porque no
/// toca la base y la pantalla lo consulta en cada cambio del formulario.
/// </remarks>
public static class ArticulosDeLicencia
{
	/// <summary>Los artículos con los plazos del régimen general.</summary>
	public static IReadOnlyList<ArticuloDeLicenciaResponse> Todos { get; } = Describir(Regimen.General);

	private static readonly IReadOnlyList<ArticuloDeLicenciaResponse> DE_SUPLENTES = Describir(Regimen.Suplente);

	/// <summary>
	/// El artículo por su nombre, con el plazo de <paramref name="regimen"/> (<see cref="RegimenesDeLicencia"/>;
	/// el general si es nulo o desconocido). Nulo si el artículo no existe.
	/// </summary>
	public static ArticuloDeLicenciaResponse? De(string? articulo, string? regimen = null) =>
		(regimen == RegimenesDeLicencia.Suplente ? DE_SUPLENTES : Todos)
			.FirstOrDefault(x => x.Articulo == articulo);

	/// <summary>
	/// Último día de una licencia de <paramref name="dias"/> días, con la misma cuenta que el dominio:
	/// días corridos o hábiles según el artículo, y corridos mientras no haya artículo elegido.
	/// </summary>
	public static DateTime UltimoDia(string? articulo, DateTime inicio, int dias) =>
		(Enum.TryParse<Articulo>(articulo, out var valor) && Enum.IsDefined(valor)
			? PlazoLegal.De(valor).Computo
			: Computo.Corridos)
		.UltimoDia(inicio, dias);

	private static IReadOnlyList<ArticuloDeLicenciaResponse> Describir(Regimen regimen) =>
		Enum.GetValues<Articulo>().Select(articulo => Describir(articulo, regimen)).ToList();

	private static ArticuloDeLicenciaResponse Describir(Articulo articulo, Regimen regimen)
	{
		var plazo = PlazoLegal.De(articulo, regimen);

		return new ArticuloDeLicenciaResponse(
			Articulo: articulo.ToString(),
			Denominacion: plazo.Denominacion,
			Norma: plazo.Norma,
			PlazoFijo: plazo.Tipo == TipoDePlazo.Fijo,
			PlazoMaximo: plazo.Tipo == TipoDePlazo.Maximo,
			Dias: plazo.Dias,
			Unidad: plazo.Computo.Unidad(),
			AdmiteIndefinida: plazo.AdmiteIndefinida,
			ResolucionAcademica: plazo.ResolucionAcademica,
			ProponeElTope: plazo.ProponeElTope);
	}
}
