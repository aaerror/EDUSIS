using Core.ServicioDivisiones.Exceptions;
using Core.ServicioCursos.Exceptions;
using Core.ServicioCursantes.DTOs.Requests;
using Core.ServicioCursantes.DTOs.Responses;
using Core.Shared.DTOs.Cursadas;
using Core.ServicioCursantes.Exceptions;
using Core.Shared;
using Core.Shared.Seguridad;
using Domain.Alumnos;
using Domain.Cursantes;
using Domain.Cursantes.Calificaciones;
using Domain.Shared;
using Domain.Usuarios;
using Microsoft.Extensions.Logging;

namespace Core.ServicioCursantes;

internal class ServicioCursante : IServicio, IServicioCursante
{
	private readonly ILogger<ServicioCursante> _logger;
	private readonly IUnitOfWork _unitOfWork;
	private readonly ISesionActual _sesion;


	public ServicioCursante(ILogger<ServicioCursante> logger, IUnitOfWork unitOfWork, ISesionActual sesion)
	{
		_sesion = sesion;
		_logger = logger;
		_unitOfWork = unitOfWork;
	}

	private async Task<Cursante> BuscarCursanteAsync(Guid unCursante)
	{
		var cursante = await _unitOfWork.Cursantes.BuscarPorIDAsync(unCursante);
		if (cursante is null)
		{
			throw new CursanteNoEncontradoException();
		}

		return cursante;
	}

	#region Inscripción
	public async Task InscribirCursanteAsync(RegistrarCursanteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.InscribirCursantes);

			var curso = await _unitOfWork.Cursos.BuscarPorIDAsync(request.CursoID);
			if (curso is null)
			{
				throw new CursoNoEncontradoException();
			}

			var division = await _unitOfWork.Divisiones.BuscarPorIDAsync(request.DivisionID);
			if (division is null)
			{
				throw new DivisionNoEncontradaException();
			}

			var cicloLectivo = CicloLectivo.Crear(request.Periodo);

			var existeInscripcion = await _unitOfWork.Cursantes.ExisteInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (existeInscripcion)
			{
				throw new InscripcionDuplicadaException();
			}

			var cantidadCursantes = await _unitOfWork.Cursantes.ContarCursantesDeDivisionAsync(division.Id, cicloLectivo);
			division.ValidarCupoDisponible(cantidadCursantes);

			var cursante = new Cursante(division.Id, request.AlumnoID, cicloLectivo, request.FechaInicio, request.EsRecursante);

			await _unitOfWork.Cursantes.AgregarAsync(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} cursante inscripto correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Condición de recursante
	public async Task ModificarCondicionDeRecursanteAsync(ModificarCondicionRecursanteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.InscribirCursantes);

			var cursante = await BuscarCursanteAsync(request.CursanteID);
			cursante.ModificarCondicionDeRecursante(request.EsRecursante);

			_unitOfWork.Cursantes.Modificar(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} condición de recursante modificada correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Baja
	public async Task RegistrarBajaDeCursanteAsync(RegistrarBajaCursanteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.InscribirCursantes);

			var cursante = await BuscarCursanteAsync(request.CursanteID);
			cursante.DarDeBaja(request.FechaBaja);

			_unitOfWork.Cursantes.Modificar(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} baja del cursante registrada correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Cambio de división
	/// <summary>
	/// Traslada al cursante a otra división del mismo ciclo lectivo: cierra la inscripción vigente
	/// y abre una nueva en la división destino.
	/// </summary>
	/// <remarks>
	/// Las dos escrituras van en una <strong>sola</strong> unidad de trabajo —un único
	/// <c>GuardarCambiosAsync</c> al final—: si se guardaran por separado, una falla intermedia
	/// dejaría al alumno sin ninguna inscripción activa en el ciclo.
	///
	/// Las calificaciones <strong>no se copian</strong>. Son entidades hijas de la inscripción que
	/// las registró y ahí quedan; el boletín las une leyendo todas las inscripciones del ciclo
	/// (<c>ContextoAcademico.ResolverCursanteAsync</c>).
	/// </remarks>
	public async Task CambiarDeDivisionAsync(CambiarDivisionCursanteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.InscribirCursantes);

			var cicloLectivo = CicloLectivo.Crear(request.Periodo);

			var inscripcionActual = await _unitOfWork.Cursantes.BuscarInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (inscripcionActual is null)
			{
				throw new CursanteNoEncontradoException();
			}

			var divisionDestino = await _unitOfWork.Divisiones.BuscarPorIDAsync(request.DivisionDestinoID);
			if (divisionDestino is null)
			{
				throw new DivisionNoEncontradaException();
			}

			if (inscripcionActual.DivisionID.Equals(divisionDestino.Id))
			{
				throw new DivisionDestinoInvalidaException();
			}

			var cantidadCursantes = await _unitOfWork.Cursantes.ContarCursantesDeDivisionAsync(divisionDestino.Id, cicloLectivo);
			divisionDestino.ValidarCupoDisponible(cantidadCursantes);

			inscripcionActual.DarDeBaja(request.FechaCambio);
			_unitOfWork.Cursantes.Modificar(inscripcionActual);

			var inscripcionNueva = new Cursante(
				divisionDestino.Id,
				inscripcionActual.AlumnoID,
				cicloLectivo,
				request.FechaCambio,
				inscripcionActual.EsRecursante);
			await _unitOfWork.Cursantes.AgregarAsync(inscripcionNueva);

			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} cursante trasladado de división correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Listado
	public async Task<IReadOnlyCollection<CursanteResponse>> ListarCursantesAsync(BuscarListadoRequest request)
	{
		try
		{
			var curso = await _unitOfWork.Cursos.BuscarPorIDAsync(request.CursoID);
			if (curso is null)
			{
				throw new CursoNoEncontradoException();
			}

			var cicloLectivo = CicloLectivo.Crear(request.Periodo);
			var cursantes = await _unitOfWork.Cursantes.BuscarPorDivisionAsync(request.DivisionID, cicloLectivo);

			var inscriptos = new List<(Cursante Cursante, Alumno Alumno)>();
			foreach (var cursante in cursantes)
			{
				var alumno = await _unitOfWork.Alumnos.BuscarPorIDAsync(cursante.AlumnoID);
				if (alumno is null)
				{
					continue;
				}

				inscriptos.Add((cursante, alumno));
			}

			// Orden de lista de clase: por apellido y luego por nombre, con las dos claves por separado
			// y no sobre "Apellido, Nombre" ya armado. La comparación es de la cultura actual, así
			// "Álvarez" queda entre las A y no después de la Z.
			return inscriptos
				.OrderBy(x => x.Alumno.DatosPersonales.Apellido, StringComparer.CurrentCultureIgnoreCase)
				.ThenBy(x => x.Alumno.DatosPersonales.Nombre, StringComparer.CurrentCultureIgnoreCase)
				.Select(x => new CursanteResponse(
					CursanteID: x.Cursante.Id,
					AlumnoID: x.Cursante.AlumnoID,
					NombreCompleto: x.Alumno.DatosPersonales.NombreCompleto(),
					Documento: x.Alumno.DatosPersonales.Documento,
					Edad: x.Alumno.DatosPersonales.Edad(),
					EsRecursante: x.Cursante.EsRecursante))
				.ToList()
				.AsReadOnly();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Historial de divisiones del alumno: todas sus inscripciones, de cualquier ciclo lectivo,
	/// activas y cerradas, ordenadas por fecha de inicio.
	/// </summary>
	/// <remarks>
	/// Es una lectura, así que no lleva guarda de permiso ni <c>GuardarCambiosAsync</c>: es el
	/// patrón vigente de las consultas de <c>Core</c>, no un olvido.
	/// </remarks>
	public async Task<IReadOnlyCollection<InscripcionHistoricaResponse>> ConsultarHistorialDeDivisionesAsync(ConsultarHistorialRequest request)
	{
		try
		{
			var inscripciones = await _unitOfWork.Cursantes.BuscarInscripcionesDelAlumnoAsync(request.AlumnoID);

			var respuesta = new List<InscripcionHistoricaResponse>();
			foreach (var inscripcion in inscripciones)
			{
				var division = await _unitOfWork.Divisiones.BuscarPorIDAsync(inscripcion.DivisionID);
				var curso = division is null ? null : await _unitOfWork.Cursos.BuscarPorIDAsync(division.CursoID);

				respuesta.Add(new InscripcionHistoricaResponse(
					CursanteID: inscripcion.Id,
					DivisionID: inscripcion.DivisionID,
					Division: division?.Descripcion ?? string.Empty,
					Grado: curso?.Grado.ToString() ?? string.Empty,
					NivelEducativo: curso?.NivelEducativo.ToString() ?? string.Empty,
					CicloLectivo: inscripcion.CicloLectivo.Periodo,
					FechaInicio: inscripcion.FechaInicio,
					FechaFin: inscripcion.FechaFin,
					EsRecursante: inscripcion.EsRecursante,
					EstaActiva: inscripcion.EstaActiva()));
			}

			return respuesta.AsReadOnly();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<IReadOnlyCollection<CalificacionResponse>> ListarCalificacionesAsync(ListarCalificacionesRequest request)
	{
		try
		{
			var cicloLectivo = CicloLectivo.Crear(request.Periodo);
			var cursante = await _unitOfWork.Cursantes.BuscarInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (cursante is null)
			{
				throw new CursanteNoEncontradoException();
			}

			var respuesta = new List<CalificacionResponse>();
			foreach (var calificacion in cursante.Calificaciones)
			{
				var materia = await _unitOfWork.Materias.BuscarPorIDAsync(calificacion.MateriaID);

				respuesta.Add(new CalificacionResponse(
					CalificacionID: calificacion.Id,
					MateriaID: calificacion.MateriaID,
					Materia: materia?.Descripcion ?? string.Empty,
					Fecha: calificacion.Fecha,
					Periodo: calificacion.Periodo.ToString(),
					EsRecuperatorio: calificacion.EsRecuperatorio,
					Rindio: calificacion.Rindio,
					Nota: calificacion.Nota,
					Aprobado: calificacion.EstaAprobado(),
					Observacion: calificacion.Observacion));
			}

			return respuesta.AsReadOnly();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Calificaciones
	public async Task<Guid> RegistrarCalificacionAsync(CrearCalificacionRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.CargarCalificaciones);

			var cicloLectivo = CicloLectivo.Crear(request.CicloLectivo);
			var cursante = await _unitOfWork.Cursantes.BuscarInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (cursante is null)
			{
				throw new CursanteNoEncontradoException();
			}

			var calificacionID = cursante.RegistrarCalificacion(request.MateriaID, request.Fecha, request.Periodo, request.EsRecuperatorio, request.Nota, request.Observacion);

			_unitOfWork.Cursantes.Modificar(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} calificación registrada correctamente.");

			return calificacionID;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<Guid> RegistrarInasistenciaAExamenAsync(RegistrarInasistenciaRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.CargarCalificaciones);

			var cicloLectivo = CicloLectivo.Crear(request.CicloLectivo);
			var cursante = await _unitOfWork.Cursantes.BuscarInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (cursante is null)
			{
				throw new CursanteNoEncontradoException();
			}

			var calificacionID = cursante.RegistrarInasistenciaAExamen(request.MateriaID, request.Fecha, request.Periodo, request.EsRecuperatorio, request.Observacion);

			_unitOfWork.Cursantes.Modificar(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} inasistencia a examen registrada correctamente.");

			return calificacionID;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task QuitarCalificacionAsync(EliminarCalificacionRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.CargarCalificaciones);

			var cicloLectivo = CicloLectivo.Crear(request.Periodo);
			var cursante = await _unitOfWork.Cursantes.BuscarInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (cursante is null)
			{
				throw new CursanteNoEncontradoException();
			}

			cursante.QuitarCalificacion(request.CalificacionID);

			_unitOfWork.Cursantes.Modificar(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} calificación eliminada correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task ModificarObservacionCalificacionAsync(ModificarObservacionCalificacionRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.CargarCalificaciones);

			var cicloLectivo = CicloLectivo.Crear(request.Periodo);
			var cursante = await _unitOfWork.Cursantes.BuscarInscripcionActivaAsync(request.AlumnoID, cicloLectivo);
			if (cursante is null)
			{
				throw new CursanteNoEncontradoException();
			}

			cursante.ModificarObservacionCalificacion(request.CalificacionID, request.Observacion);

			_unitOfWork.Cursantes.Modificar(cursante);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} observación de calificación modificada correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion
}
