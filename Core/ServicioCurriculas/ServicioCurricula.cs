using Core.ServicioCurriculas.DTOs.Requests;
using Core.ServicioCurriculas.DTOs.Responses;
using Core.Shared;
using Core.Shared.Seguridad;
using Domain.Curriculas;
using Domain.Cursantes;
using Core.ServicioCurriculas.Exceptions;
using Domain.Shared;
using Domain.Usuarios;
using Microsoft.Extensions.Logging;

namespace Core.ServicioCurriculas;

internal class ServicioCurricula : IServicio, IServicioCurricula
{
	private readonly IUnitOfWork _unitOfWork;
	private readonly ILogger<ServicioCurricula> _logger;
	private readonly ISesionActual _sesion;


	public ServicioCurricula(IUnitOfWork unitOfWork, ILogger<ServicioCurricula> logger, ISesionActual sesion)
	{
		_sesion = sesion;
		_unitOfWork = unitOfWork;
		_logger = logger;
	}

	#region Curricula: Listar, Registrar, Eliminar
	private async Task<Curricula> BuscarCurriculaAsync(CurriculaRequest request)
	{
		_logger.LogInformation($"Buscando curricula {request.CurriculaID}...");

		var unaCurricula = await _unitOfWork.Curriculas.BuscarCurriculaAsync(request.CursoID, request.CurriculaID);
		if (unaCurricula is null)
		{
			_logger.LogInformation($"No se encontró la currícula del curso.");

			throw new CurriculaNoEncontradaException();
		}

		return unaCurricula;
	}

	/// <remarks>
	/// Reusa los dos contadores del repositorio de materias —los mismos que <c>ServicioMateria</c> le
	/// pasa a <c>TopesCurriculares</c> antes de un alta— y les agrega los máximos. No valida nada: es
	/// una consulta, y la regla la sigue decidiendo el dominio en el momento del alta. Que los dos
	/// caminos lean exactamente los mismos contadores es lo que evita que la pantalla prometa un cupo
	/// que después el alta rechaza.
	/// </remarks>
	public async Task<OcupacionCurricularResponse> ConsultarOcupacionAsync(CurriculaRequest request)
	{
		try
		{
			// Exige que la currícula exista y pertenezca al curso: preguntar la ocupación de una
			// currícula de otro curso devolvería un número correcto sobre el objeto equivocado.
			await BuscarCurriculaAsync(request);

			var espacios = await _unitOfWork.Materias.TotalEspaciosSegunCurriculaAsync(request.CurriculaID);
			var horas = await _unitOfWork.Materias.TotalHorasCatedraSegunCurriculaAsync(request.CurriculaID);

			return new OcupacionCurricularResponse(
				EspaciosOcupados: espacios,
				EspaciosMaximos: TopesCurriculares.MAXIMO_ESPACIOS_CURRICULARES,
				HorasOcupadas: horas,
				HorasMaximas: TopesCurriculares.MAXIMO_HORAS_CATEDRA_SEMANALES);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<IReadOnlyCollection<CurriculaResponse>> ListarCurriculasSegunCursoAsync(CursoRequest request)
	{
		try
		{
			var curriculas = await _unitOfWork.Curriculas.CurriculasSegunCursoAsync(request.CursoID);

			_logger.LogInformation($"Se encontraron {curriculas.Count()} curriculas en el diseño curricular.");

			return curriculas.Select(Describir).ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<CurriculaResponse?> BuscarCurriculaDelCicloAsync(CurriculaDelCicloRequest request)
	{
		try
		{
			var ciclo = CicloLectivo.Crear(request.CicloLectivo);
			var curriculas = await _unitOfWork.Curriculas.CurriculasSegunCursoAsync(request.CursoID);
			var delCiclo = CurriculaDelCiclo.Elegir(curriculas, ciclo);

			return delCiclo is null ? null : Describir(delCiclo);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	private static CurriculaResponse Describir(Curricula curricula) =>
		new(
			CursoID: curricula.CursoID,
			CurriculaID: curricula.Id,
			FechaInicio: curricula.Periodo.FechaInicio,
			FechaFin: curricula.Periodo.FechaFin,
			Vigente: curricula.EstaVigente());

	public async Task RegistrarCurriculaAsync(RegistrarCurriculaRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarCurriculas);

			await _unitOfWork.BeginTransactionAsync();

			// El rollback va en un try PROPIO que arranca después de BeginTransactionAsync, y el
			// tramo no es decorativo. UnitOfWork.RollbackTransactionAsync pasa por TransaccionActual,
			// que lanza InvalidOperationException("No hay una transacción iniciada.") si no hay
			// ninguna: con un solo catch alrededor de todo el método, un PermisoDenegadoException de
			// la guarda de arriba —o un "Ya hay una transacción iniciada" del propio Begin— entraba
			// al rollback, reventaba ahí y llegaba al ViewModel disfrazado de error de transacción.
			// Justo la clase de fallo que conviene que llegue nítido: es RBAC.
			try
			{
				var curriculas = await _unitOfWork.Curriculas.CurriculasSegunCursoAsync(request.CursoID);

				// Las ya finalizadas no se tocan: el dominio rechaza cerrarlas otra vez, y su fecha de
				// fin es la que dice con qué currícula se cursó cada ciclo.
				var sinFinalizar = curriculas.Where(x => !x.Periodo.HaFinalizado()).ToList();
				if (sinFinalizar.Any(x => x.Periodo.EsIndeterminado()))
				{
					foreach (var curricula in sinFinalizar)
					{
						curricula.Desafectar();
					}
				}

				var nuevaCurricula = new Curricula(request.CursoID, request.FechaInicio, request.FechaFin);

				_unitOfWork.Curriculas.ModificarRango(sinFinalizar);
				await _unitOfWork.GuardarCambiosAsync();

				await _unitOfWork.Curriculas.AgregarAsync(nuevaCurricula);
				await _unitOfWork.GuardarCambiosAsync();

				await _unitOfWork.CommitTransactionAsync();
			}
			catch
			{
				await _unitOfWork.RollbackTransactionAsync();
				throw;
			}
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task DesafectarCurriculaAsync(CurriculaRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarCurriculas);

			var curricula = await BuscarCurriculaAsync(request);
			curricula.Desafectar();

			_unitOfWork.Curriculas.Modificar(curricula);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} diseño curricular modificado correctamente.", result);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion
}
