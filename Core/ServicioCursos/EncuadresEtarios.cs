using Core.ServicioCursos.DTOs.Responses;
using Domain.Cursos;
using Domain.Personas;

namespace Core.ServicioCursos;

/// <summary>
/// Compara la edad de un alumno con la que espera un grado, para que la pantalla lo advierta al
/// elegir el curso. La regla es de <see cref="EdadEscolar"/>; acá sólo se traducen los nombres.
/// </summary>
/// <remarks>
/// Es estático y no una consulta del servicio: los dos datos ya están en el formulario y la
/// advertencia se recalcula en cada cambio de selección, sin tocar la base.
/// </remarks>
public static class EncuadresEtarios
{
	/// <param name="nivelEducativo">Nombre del nivel, como viaja en <see cref="CursoResponse"/>.</param>
	/// <param name="grado">Nombre del grado, como viaja en <see cref="CursoResponse"/>.</param>
	public static EncuadreEtarioResponse Evaluar(DateTime fechaNacimiento, string nivelEducativo, string grado)
	{
		var nivel = Curso.ConvertirNivelEducativo(nivelEducativo);
		var valorGrado = Curso.ConvertirGrado(grado);
		var edad = DatosPersonales.Edad(fechaNacimiento);
		var encuadre = EdadEscolar.Evaluar(edad, nivel, valorGrado);

		return new EncuadreEtarioResponse(
			Edad: edad,
			EdadEsperada: EdadEscolar.EdadEsperada(nivel, valorGrado),
			AniosDeDesvio: EdadEscolar.AniosDeDesvio(edad, nivel, valorGrado),
			ConSobreedad: encuadre == EncuadreEtario.ConSobreedad,
			PorDebajoDeLaEdadEsperada: encuadre == EncuadreEtario.PorDebajoDeLaEdadEsperada);
	}
}
