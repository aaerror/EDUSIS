using Core.ServicioCursos.DTOs.Responses;
using WPF_Desktop.Shared;

namespace WPF_Desktop.ViewModels.Alumnos;

/// <summary>
/// El texto de la franja de encuadre etario, igual en el alta y en la inscripción de un alumno
/// existente. Sólo redacta: la edad, la esperada y el veredicto vienen de <c>Core</c>.
/// </summary>
/// <param name="Desvio">Los años de desvío con signo (<c>+2</c>, <c>-1</c>, <c>0</c>), para la insignia.</param>
/// <param name="Guia">
/// Qué hacer con el desvío; vacía si la edad está encuadrada. Los dos desvíos no comparten texto
/// porque no comparten causa probable: la sobreedad suele ser una trayectoria real y la edad por
/// debajo casi siempre es un error de tipeo en la fecha de nacimiento.
/// </param>
internal sealed record RedaccionDeEncuadre(string Medicion, string Desvio, string Guia)
{
	public static RedaccionDeEncuadre Vacia { get; } = new(string.Empty, string.Empty, string.Empty);

	public static RedaccionDeEncuadre De(EncuadreEtarioResponse encuadre, string nivel, string grado)
	{
		var desvio = encuadre.AniosDeDesvio;

		return new(
			Medicion: $"{encuadre.Edad} años · {Grados.Decir(grado)} de {nivel} espera {encuadre.EdadEsperada}",
			Desvio: desvio > 0 ? $"+{desvio}" : desvio.ToString(),
			Guia: encuadre switch
			{
				{ ConSobreedad: true } => "Puede ser una trayectoria con repitencia o reingreso. Revisá el legajo antes de inscribir.",
				{ PorDebajoDeLaEdadEsperada: true } => "Verificá la fecha de nacimiento: adelantar año no es una trayectoria habitual.",
				_ => string.Empty
			});
	}
}
