using Core.ServicioCurriculas.DTOs.Requests;
using Core.ServicioCurriculas.DTOs.Responses;

namespace Core.ServicioCurriculas;

public interface IServicioCurricula
{
	Task<IReadOnlyCollection<CurriculaResponse>> ListarCurriculasSegunCursoAsync(CursoRequest request);

	/// <summary>
	/// Currícula con la que se cursa o se cursó el ciclo lectivo, que puede no ser la vigente hoy.
	/// <c>null</c> si el curso no tiene ninguna para ese ciclo. Es la misma que leen el boletín y los
	/// reportes: cargar notas contra otra las dejaría fuera de esos documentos.
	/// </summary>
	Task<CurriculaResponse?> BuscarCurriculaDelCicloAsync(CurriculaDelCicloRequest request);

	/// <summary>
	/// Cuánto de la currícula está ocupado y cuánto queda, en espacios curriculares y en horas cátedra
	/// semanales. Es lo que permite mostrar el tope antes de chocarse con él.
	/// </summary>
	Task<OcupacionCurricularResponse> ConsultarOcupacionAsync(CurriculaRequest request);

	Task RegistrarCurriculaAsync(RegistrarCurriculaRequest request);

	Task DesafectarCurriculaAsync(CurriculaRequest request);
}
