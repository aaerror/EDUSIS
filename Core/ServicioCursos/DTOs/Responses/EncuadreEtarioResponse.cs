namespace Core.ServicioCursos.DTOs.Responses;

/// <summary>
/// Edad de un alumno comparada con la que espera un grado (<c>EdadEscolar</c>). Advierte, no bloquea.
/// </summary>
/// <param name="AniosDeDesvio">Positivo si el alumno es mayor de lo esperado, negativo si es menor.</param>
/// <param name="ConSobreedad">Por encima de la banda tolerada para el grado.</param>
/// <param name="PorDebajoDeLaEdadEsperada">Por debajo de la banda: casi siempre un error en la fecha de nacimiento.</param>
public sealed record EncuadreEtarioResponse(
	int Edad,
	int EdadEsperada,
	int AniosDeDesvio,
	bool ConSobreedad,
	bool PorDebajoDeLaEdadEsperada);
