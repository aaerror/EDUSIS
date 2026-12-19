using Domain.Shared.Exceptions;
using Core.ServicioDocumentos.Exceptions;
using Core.ServicioDocumentos.DTOs.Requests;
using Core.Shared;
using Core.Shared.Documentos;
using Core.Shared.Seguridad;
using Domain.Cursantes;
using Domain.Cursantes.Calificaciones;
using Domain.Shared;
using Domain.Usuarios;
using Microsoft.Extensions.Logging;

namespace Core.ServicioDocumentos;

internal class ServicioDocumento : IServicio, IServicioDocumento
{
	private readonly ILogger<ServicioDocumento> _logger;
	private readonly IUnitOfWork _unitOfWork;
	private readonly IGeneradorDocumentos _generadorDocumentos;
	private readonly IDatosInstitucionales _institucion;
	private readonly ISesionActual _sesion;

	private readonly ContextoAcademico _contexto;


	public ServicioDocumento(ILogger<ServicioDocumento> logger,
							 IUnitOfWork unitOfWork,
							 IGeneradorDocumentos generadorDocumentos,
							 IDatosInstitucionales institucion,
							 ISesionActual sesion)
	{
		_logger = logger;
		_unitOfWork = unitOfWork;
		_generadorDocumentos = generadorDocumentos;
		_institucion = institucion;
		_sesion = sesion;

		_contexto = new ContextoAcademico(unitOfWork);
	}

	#region Certificado de alumno regular
	public async Task<DocumentoGenerado> GenerarCertificadoAlumnoRegularAsync(EmitirDocumentoAlumnoRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GenerarDocumentos);

			var cursante = await ResolverAsync(request.AlumnoID, request.Periodo);

			var documento = new CertificadoAlumnoRegularDocumento(
				Alumno: Identificar(cursante),
				CicloLectivo: request.Periodo,
				FechaIngreso: cursante.Alumno.Periodo.FechaInicio,
				Emision: Emitir(request.Finalidad));

			var generado = await _generadorDocumentos.GenerarCertificadoAlumnoRegularAsync(documento);

			_logger.LogInformation($"Certificado de alumno regular emitido para el legajo {cursante.Alumno.Legajo}.");

			return generado;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Constancia de escolaridad
	public async Task<DocumentoGenerado> GenerarConstanciaEscolaridadAsync(EmitirDocumentoAlumnoRequest request)
	{
		try
		{
			// CU-29 es el único documento que comparten dos actores (Secretaría y Preceptoría):
			// con GenerarDocumentos, Preceptoría podría emitir también el certificado de alumno
			// regular (CU-28), que es sólo de Secretaría.
			_sesion.Exigir(Permiso.GenerarConstanciaEscolaridad);

			var cursante = await ResolverAsync(request.AlumnoID, request.Periodo);

			var documento = new ConstanciaEscolaridadDocumento(
				Alumno: Identificar(cursante),
				CicloLectivo: request.Periodo,
				FechaIngreso: cursante.Alumno.Periodo.FechaInicio,
				Emision: Emitir(request.Finalidad));

			var generado = await _generadorDocumentos.GenerarConstanciaEscolaridadAsync(documento);

			_logger.LogInformation($"Constancia de escolaridad emitida para el legajo {cursante.Alumno.Legajo}.");

			return generado;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	// CU-30 es el único documento exclusivo de Preceptoría; CU-28 es de Secretaría, CU-29 de las
	// dos y CU-31/32/33 de Secretaría Académica. Cada conjunto de actores tiene su permiso.
	#region Certificado de asistencia
	public async Task<DocumentoGenerado> GenerarCertificadoAsistenciaAsync(EmitirCertificadoAsistenciaRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GenerarDocumentosAsistencia);

			if (request.Desde.Date > request.Hasta.Date)
			{
				throw new FechasInconsistentesException();
			}

			if (request.Desde.Date > Reloj.Hoy)
			{
				throw new PeriodoFuturoException();
			}

			var cursante = await ResolverAsync(request.AlumnoID, request.Periodo);

			// El certificado acredita concurrencia, pero no se emite sobre un período en el que no
			// se tomó asistencia: sería una acreditación sin respaldo.
			var planillas = await _unitOfWork.PlanillasAsistencia.BuscarPorDivisionYRangoAsync(
				cursante.Division.Id, request.Desde, request.Hasta);

			var concurrio = planillas.Any(planilla => planilla.RegistroDe(cursante.Cursante.Id) is not null);
			if (!concurrio)
			{
				throw new SinAsistenciaRegistradaException();
			}

			var documento = new CertificadoAsistenciaDocumento(
				Alumno: Identificar(cursante),
				CicloLectivo: request.Periodo,
				Periodo: new RangoPeriodo(request.Desde.Date, request.Hasta.Date),
				Emision: Emitir(request.Finalidad));

			var generado = await _generadorDocumentos.GenerarCertificadoAsistenciaAsync(documento);

			_logger.LogInformation($"Certificado de asistencia emitido para el legajo {cursante.Alumno.Legajo}.");

			return generado;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Constancias de materias
	public Task<DocumentoGenerado> GenerarConstanciaMateriasAprobadasAsync(EmitirDocumentoAlumnoRequest request) =>
		GenerarConstanciaMateriasAsync(request, TipoConstanciaMaterias.Aprobadas);

	public Task<DocumentoGenerado> GenerarConstanciaMateriasPendientesAsync(EmitirDocumentoAlumnoRequest request) =>
		GenerarConstanciaMateriasAsync(request, TipoConstanciaMaterias.Pendientes);

	/// <summary>
	/// Las dos constancias recorren lo mismo —las materias de la currícula del ciclo contra las
	/// calificaciones del cursante— y se diferencian sólo en qué mitad del resultado informan.
	/// </summary>
	private async Task<DocumentoGenerado> GenerarConstanciaMateriasAsync(EmitirDocumentoAlumnoRequest request, TipoConstanciaMaterias tipo)
	{
		try
		{
			_sesion.Exigir(Permiso.GenerarDocumentosAcademicos);

			var cursante = await ResolverAsync(request.AlumnoID, request.Periodo);
			var materias = await _contexto.MateriasDelCicloAsync(cursante.Curso.Id, request.Periodo);

			var informadas = materias
				.Select(materia => new
				{
					Materia = materia,
					Aprobada = ContextoAcademico.EstaAprobada(cursante.CalificacionesDelCiclo, materia.Id)
				})
				.Where(x => x.Aprobada == (tipo == TipoConstanciaMaterias.Aprobadas))
				.OrderBy(x => x.Materia.Descripcion)
				.Select(x => new MateriaInformada(
					Materia: x.Materia.Descripcion,
					HorasCatedra: x.Materia.HorasCatedra,
					Condicion: ContextoAcademico.DescribirCondicion(cursante.CalificacionesDelCiclo, x.Materia.Id, conNota: true)))
				.ToList();

			var documento = new ConstanciaMateriasDocumento(
				Alumno: Identificar(cursante),
				CicloLectivo: request.Periodo,
				Tipo: tipo,
				Materias: informadas.AsReadOnly(),
				Emision: Emitir(request.Finalidad));

			var generado = await _generadorDocumentos.GenerarConstanciaMateriasAsync(documento);

			_logger.LogInformation($"Constancia de materias {tipo.ToString().ToLower()} emitida para el legajo {cursante.Alumno.Legajo}.");

			return generado;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Boletín de calificaciones
	public async Task<DocumentoGenerado> GenerarBoletinCalificacionesAsync(EmitirDocumentoAlumnoRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GenerarDocumentosAcademicos);

			var cursante = await ResolverAsync(request.AlumnoID, request.Periodo);
			var materias = await _contexto.MateriasDelCicloAsync(cursante.Curso.Id, request.Periodo);

			var filas = materias
				.OrderBy(materia => materia.Descripcion)
				.Select(materia => new FilaBoletin(
					Materia: materia.Descripcion,
					PrimerCuatrimestre: ContextoAcademico.DescribirNota(cursante.CalificacionesDelCiclo, materia.Id, Periodo.PrimerCuatrimestre),
					SegundoCuatrimestre: ContextoAcademico.DescribirNota(cursante.CalificacionesDelCiclo, materia.Id, Periodo.SegundoCuatrimestre),
					Final: ContextoAcademico.DescribirNota(cursante.CalificacionesDelCiclo, materia.Id, Periodo.Final),
					Recuperacion: ContextoAcademico.DescribirRecuperacion(cursante.CalificacionesDelCiclo, materia.Id),
					Condicion: ContextoAcademico.DescribirCondicion(cursante.CalificacionesDelCiclo, materia.Id, conNota: true)))
				.ToList();

			var documento = new BoletinCalificacionesDocumento(
				Alumno: Identificar(cursante),
				CicloLectivo: request.Periodo,
				Filas: filas.AsReadOnly(),
				Emision: Emitir(request.Finalidad));

			var generado = await _generadorDocumentos.GenerarBoletinCalificacionesAsync(documento);

			_logger.LogInformation($"Boletín de calificaciones emitido para el legajo {cursante.Alumno.Legajo}.");

			return generado;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Ciclos lectivos
	public async Task<IReadOnlyCollection<string>> ListarCiclosLectivosAsync()
	{
		try
		{
			// No es un caso de uso: es el combo de período de la pantalla de documentación, que
			// sirve por igual a los seis documentos. Exigir uno solo de los cuatro permisos
			// dejaría a algún actor sin poder elegir período para lo que sí puede emitir.
			_sesion.ExigirAlguno(new[]
			{
				Permiso.GenerarDocumentos,
				Permiso.GenerarConstanciaEscolaridad,
				Permiso.GenerarDocumentosAsistencia,
				Permiso.GenerarDocumentosAcademicos
			});

			var ciclos = await _unitOfWork.Cursantes.ListarCiclosLectivosAsync();

			return ciclos.Select(x => x.Periodo).ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Resolución
	private async Task<ContextoCursante> ResolverAsync(Guid alumnoID, string periodo) =>
		await _contexto.ResolverCursanteAsync(alumnoID, CicloLectivo.Crear(periodo));

	private static IdentificacionAlumno Identificar(ContextoCursante cursante) =>
		new(NombreCompleto: cursante.Alumno.DatosPersonales.NombreCompleto(),
			Documento: cursante.Alumno.DatosPersonales.Documento,
			Legajo: cursante.Alumno.Legajo,
			NivelEducativo: cursante.Curso.NivelEducativo.ToString(),
			Curso: ContextoAcademico.Describir(cursante.Curso.Grado),
			Division: cursante.Division.Descripcion);

	private MetadatosEmision Emitir(string? finalidad) =>
		new(Localidad: _institucion.Localidad,
			Fecha: Reloj.Hoy,
			Finalidad: string.IsNullOrWhiteSpace(finalidad) ? null : finalidad.Trim());
	#endregion

}
