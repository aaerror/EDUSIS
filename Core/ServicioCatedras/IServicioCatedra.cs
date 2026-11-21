using Core.ServicioCatedras.DTOs.Requests;
using Core.ServicioCatedras.DTOs.Responses;

namespace Core.ServicioCatedras;

public interface IServicioCatedra
{
	Task<Guid> CrearCatedraAsync(CrearCatedraRequest request);

	Task<Guid> DesignarDocenteAsync(DesignarDocenteRequest request);
	/// <summary>
	/// Designa y pone en funciones de forma atómica: si poner en funciones falla, la designación
	/// no queda persistida.
	/// </summary>
	Task<Guid> DesignarYPonerEnFuncionesAsync(DesignarDocenteRequest request);

	Task PonerEnFuncionesAsync(PonerEnFuncionesRequest request);
	Task RelevarDeFuncionesAsync(RelevarDeFuncionesRequest request);

	Task PasarAInterinoAsync(PasarAInterinoRequest request);
	Task FinalizarDesignacionAsync(FinalizarDesignacionRequest request);

	Task AgregarHorarioAsync(AgregarHorarioRequest request);
	Task QuitarHorarioAsync(QuitarHorarioRequest request);

	Task<IReadOnlyCollection<CatedraResponse>> ListarCatedrasSegunMateriaAsync(ListarCatedrasSegunMateriaRequest request);
	Task<IReadOnlyCollection<CatedraResponse>> ListarCatedrasSegunDivisionAsync(ListarCatedrasSegunDivisionRequest request);
	Task<IReadOnlyCollection<CatedraResponse>> ListarCatedrasSegunDocenteAsync(ListarCatedrasSegunDocenteRequest request);

	Task<IReadOnlyCollection<CatedraSinDocenteEnFuncionesResponse>> ListarCatedrasSinDocenteEnFuncionesAsync();
	Task<int> ContarCatedrasSinDocenteEnFuncionesAsync();
	/// <summary>
	/// Las cátedras donde el docente tiene una designación vigente y nadie está en funciones: las que
	/// dejó sin cubrir al entrar en licencia.
	/// </summary>
	Task<IReadOnlyCollection<CatedraSinDocenteEnFuncionesResponse>> ListarCatedrasSinDocenteSegunDocenteAsync(ListarCatedrasSegunDocenteRequest request);

	Task<IReadOnlyCollection<SituacionRevistaResponse>> ListarSituacionesRevistaAsync(ListarSituacionesRevistaRequest request);
	Task<IReadOnlyCollection<HorarioResponse>> ListarHorariosSegunCatedraAsync(ListarHorariosRequest request);
}
