using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.DTOs.Responses;
using Core.Shared.DTOs.Personas.Requests;

namespace Core.ServicioDocentes;

public interface IServicioDocente
{
	Task<PerfilDocenteResponse> VerPerfilDocenteAsync(DocenteIDRequest request);
	Task<ResumenDocenteResponse> VerResumenDocenteAsync(DocenteIDRequest request);

	Task<IReadOnlyCollection<LegajoDocenteResponse>> ListarDocentesAsync();
	Task<IReadOnlyCollection<LegajoDocenteResponse>> ListarDocentesActivosAsync();
	Task<IReadOnlyCollection<LegajoDocenteResponse>> BuscarDocenteSegunNombreCompletoAsync(NombreCompletoRequest request);
	Task<IReadOnlyCollection<LegajoDocenteResponse>> ListarPreceptoresActivosAsync();
	Task<AlertasDocentesResponse> ConsultarAlertasDocentesAsync();

	Task<LegajoDocenteResponse> MostrarLegajoDocenteAsync(DocenteIDRequest request);
	/// <returns>El identificador del docente registrado, para que la pantalla abra su ficha.</returns>
	Task<Guid> RegistrarDocenteAsync(RegistrarDocenteRequest request);
	Task ActualizarContacto(CambiarContactoRequest request);
	Task ActualizarDomicilio(CambiarDomicilioRequest request);
	Task ActualizarSexo(CambiarSexoRequest request);
	Task CorregirIdentificacionDocenteAsync(CorregirIdentificacionDocenteRequest request);
	Task DesafectarDocenteAsync(DocenteIDRequest request);
	Task<ImpactoDesafectacionDocenteResponse> ConsultarImpactoDesafectacionDocenteAsync(DocenteIDRequest request);
	Task ReactivarDocenteAsync(DocenteIDRequest request);
	Task EliminarDocenteAsync(DocenteIDRequest request);
	Task<ImpactoEliminacionDocenteResponse> ConsultarImpactoEliminacionDocenteAsync(DocenteIDRequest request);

	#region Puesto
	Task<IReadOnlyCollection<PuestoResponse>> ListarPuestosDocentesAsync(DocenteIDRequest request);
	Task AgregarPuestoDocenteAsync(RegistrarPuestoDocenteRequest request);
	Task EditarPuestoDocenteAsync(EditarPuestoDocenteRequest request);
	Task ActivarPuestoDocenteAsync(ActivarPuestoDocenteRequest request);
	Task RevocarPuestoDocenteAsync(RevocarPuestoDocenteRequest request);
	Task EliminarPuestoDocenteAsync(EliminarPuestoDocenteRequest request);
	#endregion
}