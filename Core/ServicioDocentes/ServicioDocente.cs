using Core.ServicioDocentes.DTOs.Requests;
using Core.ServicioDocentes.Exceptions;
using Core.ServicioDocentes.DTOs.Responses;
using Core.Shared.DTOs.Personas.Requests;
using Core.Shared.DTOs.Personas.Responses;
using Core.Shared;
using Core.Shared.Documentos;
using Core.ServicioCatedras.DTOs.Responses;
using Core.ServicioLicencias.DTOs.Responses;
using Domain.Docentes.Puestos;
using Domain.Docentes;
using Domain.Personas.Domicilios;
using Domain.Personas;
using Domain.Shared;
using Microsoft.Extensions.Logging;
using Core.Shared.Seguridad;
using Domain.Usuarios;
using EstadoLicencia = Domain.Licencias.Estado;
using Licencia = Domain.Licencias.Licencia;

namespace Core.ServicioDocentes;

internal class ServicioDocente : IServicio, IServicioDocente
{
	private readonly ILogger<ServicioDocente> _logger;
	private readonly IUnitOfWork _unitOfWork;
	private readonly ISesionActual _sesion;


	public ServicioDocente(ILogger<ServicioDocente> logger, IUnitOfWork unitOfWork, ISesionActual sesion)
	{
		_sesion = sesion;
		_logger = logger;
		_unitOfWork = unitOfWork;
	}

	private async Task<Docente> BuscarDocentePorIDAsync(Guid docenteID)
	{
		try
		{
			var docente = await _unitOfWork.Docentes.BuscarPorIDAsync(docenteID);

			if (docente is null)
			{
				throw new DocenteNoEncontradoException();
			}

			return docente;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	#region Docente: Listar, Registrar, Modificar, Eliminar
	public async Task<PerfilDocenteResponse> VerPerfilDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			var docente = await BuscarDocentePorIDAsync(request.DocenteID);

			var informacionPersonal = new DatosPersonalesResponse(
				Apellido: docente.DatosPersonales.Apellido,
				Nombre: docente.DatosPersonales.Nombre,
				DNI: docente.DatosPersonales.Documento,
				Sexo: docente.DatosPersonales.Sexo.ToString(),
				FechaNacimiento: docente.DatosPersonales.FechaNacimiento.Date,
				Nacionalidad: docente.DatosPersonales.Nacionalidad);

			var domicilio = new DomicilioResponse(
				Calle: docente.Domicilio.Direccion.Calle,
				Altura: docente.Domicilio.Direccion.Altura,
				Vivienda: docente.Domicilio.Direccion.Vivienda.ToString(),
				Observacion: docente.Domicilio.Direccion.Observacion,
				Localidad: docente.Domicilio.Ubicacion.Localidad,
				Provincia: docente.Domicilio.Ubicacion.Provincia,
				Pais: docente.Domicilio.Ubicacion.Pais);

			var contacto = new ContactoResponse(
				Telefono: docente.Telefono,
				Email: docente.Email);

			return new PerfilDocenteResponse(
				DocenteID: docente.Id,
				InformacionPersonalDTO: informacionPersonal,
				DomicilioDTO: domicilio,
				ContactoDTO: contacto)
			{
				Legajo = docente.Legajo,
				CUIL = docente.CUIL
			};
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// La situación laboral del docente (UI-72): puestos, licencias en curso, designaciones vigentes
	/// con horarios y la cuenta. Consulta sin guarda.
	/// </summary>
	/// <remarks>
	/// Cruza agregados por sus repositorios, sin tocar ninguno: los rótulos de materia y división se
	/// resuelven en una consulta por catálogo para todas las designaciones, como el listado de
	/// cátedras. Una designación cerrada no aparece: es historial de la cátedra, no carga del docente.
	/// </remarks>
	public async Task<ResumenDocenteResponse> VerResumenDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			var docente = await BuscarDocentePorIDAsync(request.DocenteID);

			var puestos = docente.Puestos
				.OrderBy(x => x.Estado)
				.ThenByDescending(x => x.Periodo.FechaInicio)
				.Select(x => new PuestoResponse(
					PuestoID: x.Id,
					Estado: x.Estado.ToString(),
					Posicion: x.Posicion.ToString(),
					EsEventual: x.EsEventual,
					FechaInicio: x.Periodo.FechaInicio,
					FechaFin: x.Periodo.FechaFin,
					Activo: x.EstaActivo()))
				.ToList();

			var licencias = (await _unitOfWork.Licencias.BuscarLicenciasDeDocenteAsync(docente.Id))
				.Where(x => x.Estado.Equals(EstadoLicencia.Pendiente) || x.Estado.Equals(EstadoLicencia.Activa))
				.OrderBy(x => x.Periodo.FechaInicio)
				.Select(x => new LicenciaResponse(
					LicenciaID: x.Id,
					DocenteID: x.DocenteID,
					Articulo: x.Articulo.ToString(),
					Estado: x.Estado.ToString(),
					Dias: x.Dias,
					FechaInicio: x.Periodo.FechaInicio.Date,
					FechaFin: x.Periodo.FechaFin,
					Observacion: x.Observacion,
					Vencida: x.EstaVencida()))
				.ToList();

			var designaciones = await DesignacionesVigentesAsync(docente.Id);

			var usuario = await _unitOfWork.Usuarios.BuscarPorDocenteAsync(docente.Id);
			var cuenta = usuario is null
				? null
				: new CuentaDelDocenteResponse(usuario.Username, usuario.Roles.Select(x => x.Descripcion).ToList());

			return new ResumenDocenteResponse(
				DocenteID: docente.Id,
				Legajo: docente.Legajo,
				Activo: docente.Activo,
				Puestos: puestos,
				Licencias: licencias,
				Designaciones: designaciones,
				Cuenta: cuenta);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	private async Task<IReadOnlyCollection<DesignacionDelDocenteResponse>> DesignacionesVigentesAsync(Guid docenteID)
	{
		var vigentes = (await _unitOfWork.Catedras.CatedrasSegunDocenteAsync(docenteID))
			.SelectMany(catedra => catedra.SituacionesRevista
				.Where(s => s.DocenteID.Equals(docenteID) && s.EsCargoVigente())
				.Select(situacion => (Catedra: catedra, Situacion: situacion)))
			.ToList();

		var materias = await _unitOfWork.Materias.DescripcionesAsync(vigentes.Select(x => x.Catedra.MateriaID));
		var divisiones = (await _unitOfWork.Divisiones.BuscarPorIDsAsync(vigentes.Select(x => x.Catedra.DivisionID))).ToDictionary(x => x.Id);
		var cursos = (await _unitOfWork.Cursos.BuscarTodosAsync()).ToDictionary(x => x.Id);

		return vigentes
			.Select(x =>
			{
				var division = divisiones.GetValueOrDefault(x.Catedra.DivisionID);
				var curso = division is null ? null : cursos.GetValueOrDefault(division.CursoID);

				return new DesignacionDelDocenteResponse(
					CatedraID: x.Catedra.Id,
					Materia: materias.GetValueOrDefault(x.Catedra.MateriaID, string.Empty),
					Division: division is null
						? string.Empty
						: curso is null ? division.Descripcion : ContextoAcademico.DescribirTrayectoria(curso, division),
					Cargo: x.Situacion.Cargo.ToString(),
					EnFunciones: x.Situacion.Id.Equals(x.Catedra.SituacionEnFuncionesID),
					FechaInicio: x.Situacion.Periodo.FechaInicio,
					FechaFin: x.Situacion.Periodo.FechaFin,
					CargaHoraria: x.Catedra.CargaHoraria,
					Horarios: x.Catedra.Horarios
						.OrderBy(h => h.DiaSemana)
						.ThenBy(h => h.HoraInicio)
						.Select(h => new HorarioResponse(
							Turno: h.Turno.ToString(),
							Dia: h.DiaSemana.ToString(),
							HoraInicio: h.HoraInicio,
							HoraFin: h.HoraFin))
						.ToList());
			})
			.OrderBy(x => x.Division)
			.ThenBy(x => x.Materia)
			.ToList();
	}

	/// <summary>
	/// Todos los legajos, activos y desafectados: el índice de docentes filtra en memoria. Sin él, un
	/// desafectado desaparecía de la pantalla y no había cómo consultarlo ni reactivarlo.
	/// </summary>
	public async Task<IReadOnlyCollection<LegajoDocenteResponse>> ListarDocentesAsync()
	{
		try
		{
			var docentes = await _unitOfWork.Docentes.BuscarLegajosAsync(soloActivos: false);
			var licencias = await _unitOfWork.Licencias.BuscarAprobadasDeDocentesAsync(docentes.Where(x => x.Activo).Select(x => x.Id));

			var enLicencia = licencias
				.Where(x => x.EstaActiva())
				.Select(x => x.DocenteID)
				.ToHashSet();

			return docentes
				.Select(x => ALegajoDocenteResponse(x, enLicencia.Contains(x.Id)))
				.ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"Excepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Las alertas del panel de Docentes (UI-84), sobre el personal activo. Cada criterio es un
	/// método del dominio: la consulta sólo agrupa.
	/// </summary>
	/// <remarks>
	/// Dos lecturas: los docentes activos con sus puestos y sus licencias aprobadas. Vencida y por
	/// vencer las decide <c>Licencia</c> sobre el resultado, como en el resumen del docente, para no
	/// reescribir la vigencia de <c>RangoFechas</c> en la consulta.
	/// </remarks>
	public async Task<AlertasDocentesResponse> ConsultarAlertasDocentesAsync()
	{
		try
		{
			var docentes = await _unitOfWork.Docentes.BuscarActivosAsync();
			var licencias = await _unitOfWork.Licencias.BuscarAprobadasDeDocentesAsync(docentes.Select(x => x.Id));

			IReadOnlyCollection<Guid> DocentesQue(Func<Docente, bool> criterio) =>
				docentes.Where(criterio).Select(x => x.Id).ToList();

			IReadOnlyCollection<Guid> DocentesConLicenciaQue(Func<Licencia, bool> criterio) =>
				licencias.Where(criterio).Select(x => x.DocenteID).Distinct().ToList();

			return new AlertasDocentesResponse(
				PuestosPendientesDeActivar: DocentesQue(x => x.Puestos.Any(p => p.EstaPendienteDeActivar())),
				PuestosPendientesAFuturo: DocentesQue(x => x.Puestos.Any(p => p.EstaPendienteAFuturo())),
				LicenciasVencidas: DocentesConLicenciaQue(x => x.EstaVencida()),
				LicenciasPorVencer: DocentesConLicenciaQue(x => x.EstaPorVencer()),
				SinPuesto: DocentesQue(x => x.NoTienePuestos()),
				ProximosAJubilarse: DocentesQue(x => x.EstaProximoAJubilarse()),
				DiasDeAvisoDeVencimiento: Licencia.DiasDeAvisoDeVencimiento,
				MesesDeAvisoDeJubilacion: Docente.MesesDeAvisoDeJubilacion);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"Excepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<IReadOnlyCollection<LegajoDocenteResponse>> ListarDocentesActivosAsync()
	{
		try
		{
			var docentes = await _unitOfWork.Docentes.BuscarLegajosAsync(soloActivos: true);

			_logger.LogInformation($"Se encontraron {docentes.Count()} docentes activos.");

			return docentes
				.Select(ALegajoDocenteResponse)
				.ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"Excepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<IReadOnlyCollection<LegajoDocenteResponse>> BuscarDocenteSegunNombreCompletoAsync(NombreCompletoRequest request)
	{
		try
		{
			var docentes = await _unitOfWork.Docentes
				.BuscarSegunNombreCompletoAsync(request.NombreCompleto);

			var log = $"Se encontraron {docentes.Count()} docentes con coincidencias en el nombre completo.";
			_logger.LogInformation(log);

			return docentes
				.Select(ALegajoDocenteResponse)
				.ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<IReadOnlyCollection<LegajoDocenteResponse>> ListarPreceptoresActivosAsync()
	{
		try
		{
			// El repositorio filtra por estado del puesto; la vigencia y que el docente siga activo las
			// decide el dominio.
			var preceptores = (await _unitOfWork.Docentes.BuscarSegunPosicionAsync(Posicion.Preceptor))
				.Where(x => x.EjercePosicion(Posicion.Preceptor))
				.ToList();

			_logger.LogInformation($"Se encontraron {preceptores.Count()} preceptores activos.");

			return preceptores
				.Select(ALegajoDocenteResponse)
				.ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"Excepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<LegajoDocenteResponse> MostrarLegajoDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			var docente = await BuscarDocentePorIDAsync(request.DocenteID);

			return ALegajoDocenteResponse(docente);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task<Guid> RegistrarDocenteAsync(RegistrarDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			if (request is null)
			{
				throw new ArgumentNullException(nameof(request), "Datos incompletos para registrar el docente.");
			}

			var dniYaRegistrado = await _unitOfWork.Docentes
				.ExisteDocumentoAsync(request.DatosPersonales.Documento);
			if (dniYaRegistrado)
			{
				_logger.LogInformation($"D.N.I. del docente ya registrado.");
				throw new DocumentoDocenteDuplicadoException();
			}

			// Normalizado: se persiste sin guiones, y con el texto del pedido un CUIL con guiones no
			// encontraba a su duplicado.
			var cuilYaRegistrado = await _unitOfWork.Docentes
				.ExisteCuilAsync(Docente.NormalizarCuil(request.CUIL, request.DatosPersonales.Documento));
			if (cuilYaRegistrado)
			{
				_logger.LogInformation($"CUIL del docente ya registrado.");
				throw new CuilDocenteDuplicadoException();
			}

			var legajoYaRegistrado = await _unitOfWork.Docentes
				.ExisteLegajoAsync(request.Legajo);
			if (legajoYaRegistrado)
			{
				_logger.LogInformation($"Legajo del docente ya registrado.");
				throw new LegajoDocenteDuplicadoException();
			}

			var datosPersonales = DatosPersonales.Crear(
				apellido: request.DatosPersonales.Apellido,
				nombre: request.DatosPersonales.Nombre,
				dni: request.DatosPersonales.Documento,
				sexo: request.DatosPersonales.Sexo,
				fechaNacimiento: request.DatosPersonales.FechaNacimiento,
				nacionalidad: request.DatosPersonales.Nacionalidad);

			var domicilio = Domicilio.Crear(
				calle: request.Domicilio.Calle,
				altura: request.Domicilio.Altura,
				vivienda: request.Domicilio.Vivienda,
				observacion: request.Domicilio.Observacion,
				localidad: request.Domicilio.Localidad,
				provincia: request.Domicilio.Provincia,
				pais: request.Domicilio.Pais);

			var nuevoDocente = new Docente(
				legajo: request.Legajo,
				cuil: request.CUIL,
				fechaAlta: request.FechaAlta,
				datosPersonales: datosPersonales,
				domicilio: domicilio,
				email: request.Contacto.Email,
				telefono: request.Contacto.Telefono);

			nuevoDocente.AsignarCargoDocente(
				request.Puesto.Posicion,
				request.Puesto.Estado,
				request.Puesto.FechaInicio,
				request.Puesto.FechaFin);

			await _unitOfWork.Docentes.AgregarAsync(nuevoDocente);
			await _unitOfWork.GuardarCambiosAsync();

			return nuevoDocente.Id;
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task ActualizarContacto(CambiarContactoRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			_logger.LogInformation($"Actualizando datos de contacto del docente...");

			var unDocente = await BuscarDocentePorIDAsync(request.PersonaID);
			unDocente.CambiarEmail(request.Email);
			unDocente.CambiarTelefono(request.Telefono);

			_unitOfWork.Docentes.Modificar(unDocente);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Datos de contactos actualizados correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task ActualizarDomicilio(CambiarDomicilioRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			_logger.LogInformation($"Actualizando domicilio del docente...");

			var unDocente = await BuscarDocentePorIDAsync(request.PersonaID);

			var nuevoDomicilio = Domicilio.Crear(
				request.Calle,
				request.Altura,
				request.Vivienda,
				request.Observacion,
				request.Localidad,
				request.Provincia,
				request.Pais);
			unDocente.CambiarDomicilio(nuevoDomicilio);

			_unitOfWork.Docentes.Modificar(unDocente);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Domicilio actualizado correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task ActualizarSexo(CambiarSexoRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			_logger.LogInformation($"Actualizando datos de sexo del docente...");

			var unDocente = await BuscarDocentePorIDAsync(request.PersonaID);

			// CorregirNombreYSexo y no CambiarSexo: el bloque edita apellido, nombre y sexo juntos, y
			// CambiarSexo rechazaba el guardado si el sexo no cambiaba, así que corregir sólo el
			// nombre era imposible.
			unDocente.CorregirNombreYSexo(request.Apellido, request.Nombre, request.Sexo);

			_unitOfWork.Docentes.Modificar(unDocente);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Sexo actualizado correctamente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Corrige legajo, CUIL y documento de un docente ya registrado.
	/// </summary>
	/// <remarks>
	/// La unicidad se controla contra los demás: el propio docente queda excluido, así que guardar sin
	/// cambios no choca consigo mismo. El documento se compara contra todas las personas porque el
	/// índice único es de la tabla persona, compartida con alumnos.
	/// </remarks>
	public async Task CorregirIdentificacionDocenteAsync(CorregirIdentificacionDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			if (await _unitOfWork.Docentes.ExisteLegajoAsync(request.Legajo, unDocente.Id))
			{
				throw new LegajoDocenteDuplicadoException();
			}

			if (await _unitOfWork.Docentes.ExisteDocumentoDeOtraPersonaAsync(request.Documento, unDocente.Id))
			{
				throw new DocumentoDocenteDuplicadoException();
			}

			// Después del documento: normalizar el CUIL ya lo compara con el documento, y un documento
			// ajeno tiene que informarse como tal y no como un CUIL que no le corresponde.
			if (await _unitOfWork.Docentes.ExisteCuilAsync(Docente.NormalizarCuil(request.CUIL, request.Documento), unDocente.Id))
			{
				throw new CuilDocenteDuplicadoException();
			}

			unDocente.CorregirIdentificacion(request.Legajo, request.CUIL, request.Documento);

			_unitOfWork.Docentes.Modificar(unDocente);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Identificación del docente {unDocente.Id} corregida.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Da de baja al docente conservando su legajo: cierra su período, sus puestos y sus licencias
	/// abiertas, y lo marca inactivo. No borra nada que tenga historia.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Es exactamente lo que hacía <c>QuitarDocenteAsync</c>, con el nombre que le corresponde. Ese
	/// método decía "quitar" y tenía el borrado real comentado en la línea de al lado
	/// (<c>// _unitOfWork.Docentes.Eliminar(docenteID);</c>): un soft delete con nombre de borrado,
	/// que es un nombre que miente. La regla es que
	/// <em>eliminar</em> sea siempre borrado físico y que el soft delete lleve una palabra de negocio
	/// propia — acá, <em>desafectar</em>, que es la que ya usaba el dominio
	/// (<c>Docente.Desafectar()</c>, con su <c>DocenteDesafectadoDomainEvent</c>).
	/// </para>
	/// <para>
	/// <strong>Rechaza lo que cruza a otros agregados y no se puede cerrar solo</strong>, con el mismo
	/// criterio que el borrado: designaciones vigentes (la cátedra quedaría sin ocupante sin pasar por
	/// sus reglas), divisiones a cargo como preceptor y la única cuenta de administrador (el desafectado
	/// ya no ingresa). Una licencia aprobada siempre está en curso o vencida: el dominio no admite
	/// registrarla con inicio futuro, así que toda licencia aprobada tiene reintegro que registrar.
	/// Antes no tenía ninguna guarda y era más permisiva que el borrado físico.
	/// </para>
	/// <para>
	/// Lo que sí se cierra solo: los puestos, dentro de <c>Docente.Desafectar()</c>, y las licencias
	/// pendientes o en curso, en el handler de <c>DocenteDesafectadoDomainEvent</c>, en el mismo guardado.
	/// </para>
	/// </remarks>
	public async Task DesafectarDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			var impacto = await EvaluarDesafectacionAsync(unDocente);
			if (impacto.DesignacionesVigentes > 0)
			{
				throw new DesafectacionConDesignacionesVigentesException();
			}

			if (impacto.DivisionesACargo > 0)
			{
				throw new DesafectacionDePreceptorException();
			}

			if (impacto.EsElUltimoAdministrador)
			{
				throw new DesafectacionDelUltimoAdministradorException();
			}

			unDocente.Desafectar();

			_unitOfWork.Docentes.Modificar(unDocente);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Docente {unDocente.Id} desafectado.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Qué cerraría la desafectación del docente, y qué la impide si algo la impide.
	/// </summary>
	/// <remarks>
	/// Lectura con guarda de permiso, como la del impacto de eliminación: existe sólo para servir a la baja.
	/// </remarks>
	public async Task<ImpactoDesafectacionDocenteResponse> ConsultarImpactoDesafectacionDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			return await EvaluarDesafectacionAsync(unDocente);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Única cuenta de lo que bloquea y de lo que cierra la baja: la usan la consulta del diálogo y
	/// las guardas del caso de uso, para que la pantalla no prometa algo que Core rechaza.
	/// </summary>
	private async Task<ImpactoDesafectacionDocenteResponse> EvaluarDesafectacionAsync(Docente unDocente)
	{
		var catedras = await _unitOfWork.Catedras.CatedrasSegunDocenteAsync(unDocente.Id);
		var designacionesVigentes = catedras.SelectMany(x => x.SituacionesRevista)
											.Count(x => x.DocenteID.Equals(unDocente.Id) && x.EsCargoVigente());

		var divisiones = await _unitOfWork.Divisiones.BuscarPorPreceptorAsync(unDocente.Id);

		var usuario = await _unitOfWork.Usuarios.BuscarPorDocenteAsync(unDocente.Id);
		var esElUltimoAdministrador = usuario is not null
								   && usuario.Roles.Any(x => x.Id == Rol.Admin.Id)
								   && await _unitOfWork.Usuarios.ContarUsuariosConRolAsync(Rol.Admin.Id) <= 1;

		var licencias = await _unitOfWork.Licencias.BuscarLicenciasDeDocenteAsync(unDocente.Id);

		return new ImpactoDesafectacionDocenteResponse(
			DesignacionesVigentes: designacionesVigentes,
			DivisionesACargo: divisiones.Count,
			EsElUltimoAdministrador: esElUltimoAdministrador,
			PuestosActivos: unDocente.Puestos.Count(x => x.Estado == EstadoPuesto.Activo),
			PuestosPendientes: unDocente.Puestos.Count(x => x.Estado == EstadoPuesto.Pendiente),
			LicenciasPendientes: licencias.Count(x => x.Estado == EstadoLicencia.Pendiente),
			LicenciasEnCurso: licencias.Count(x => x.Estado == EstadoLicencia.Activa));
	}

	/// <summary>
	/// Reincorpora a un docente desafectado. Sus cargos no vuelven solos: se cargan de nuevo.
	/// </summary>
	public async Task ReactivarDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);
			unDocente.Reactivar();

			_unitOfWork.Docentes.Modificar(unDocente);
			await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"Docente {unDocente.Id} reactivado.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	/// <summary>
	/// Elimina el legajo del docente y lo que es suyo: sus licencias, su usuario y sus puestos.
	/// Rechaza si tiene designaciones vigentes en cátedras.
	/// </summary>
	/// <remarks>
	/// <para>
	/// <strong>Las dos guardas corren antes de abrir la transacción</strong> y responden a la
	/// distinción que gobierna todo este caso de uso: cuando se borra un alumno se destruye SU
	/// historia; cuando se borra un docente se destruye la de OTROS.
	/// </para>
	/// <para>
	/// <strong>Designaciones vigentes → rechaza.</strong> La situación de revista es la designación
	/// del docente en una cátedra, y la cátedra pertenece a otra materia, otro agregado. Si
	/// cascadeara, una cátedra perdería su ocupante en silencio sin pasar por una sola regla de
	/// <c>Catedra</c> —que valida ocupante único en <c>Designar</c>—. Es la misma forma de guarda que
	/// usa el curso con sus divisiones: antes de borrar esto, desarmá lo que cuelga de él.
	/// </para>
	/// <para>
	/// <strong>Último administrador → rechaza.</strong> Ver <c>UltimoAdministradorException</c>: sin
	/// ninguna cuenta con <c>AdministrarUsuarios</c> y <c>AsignarRoles</c>, el sistema queda sin forma
	/// de recuperar su propia administración desde la aplicación.
	/// </para>
	/// <para>
	/// Lo que sí cascadea es lo que no tiene vida propia sin el docente: sus licencias, su usuario
	/// —con sus roles, por la cascada de <c>usuario_rol</c>— y sus puestos, que caen solos porque
	/// <c>FK_PUESTO_DOCENTE</c> es la única <c>Cascade</c> de las seis claves ajenas que apuntan a
	/// <c>docente</c>.
	/// </para>
	/// <para>
	/// Las divisiones <strong>no</strong> se borran: se les vacía el cargo de preceptor con
	/// <c>Division.QuitarPreceptor()</c>, que ya existe con su invariante. El cargo vacante es un
	/// estado que el dominio modela (<c>EstaCargoPreceptorVacante</c>), así que la división queda
	/// consistente y operativa, nada más que sin preceptor.
	/// </para>
	/// <para>
	/// Las planillas que el docente firmó tampoco se tocan: conservan su <c>PreceptorID</c> como
	/// firma histórica. Es posible porque <c>FK_PLANILLA_ASISTENCIA_DOCENTE</c> se quitó por migración
	/// —ver <c>PlanillasAsistenciaConfiguration</c>—: borrar el legajo no desfirma la planilla.
	/// </para>
	/// </remarks>
	public async Task EliminarDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			var catedras = await _unitOfWork.Catedras.CatedrasSegunDocenteAsync(unDocente.Id);
			var vigentes = catedras.SelectMany(x => x.SituacionesRevista)
								   .Count(x => x.DocenteID.Equals(unDocente.Id) && x.EsCargoVigente());
			unDocente.ValidarSePuedeEliminar(vigentes);

			var usuario = await _unitOfWork.Usuarios.BuscarPorDocenteAsync(unDocente.Id);
			if (usuario is not null)
			{
				var administradores = await _unitOfWork.Usuarios.ContarUsuariosConRolAsync(Rol.Admin.Id);
				usuario.ValidarSePuedeEliminar(administradores);
			}

			await _unitOfWork.BeginTransactionAsync();

			try
			{
				// 1. El cargo de preceptor de cada división que tenga a cargo. No se borra la
				//    división: queda con el cargo vacante, que es un estado legítimo del dominio.
				var divisiones = await _unitOfWork.Divisiones.BuscarPorPreceptorAsync(unDocente.Id);
				foreach (var division in divisiones)
				{
					division.QuitarPreceptor();
				}

				_unitOfWork.Divisiones.ModificarRango(divisiones);
				await _unitOfWork.GuardarCambiosAsync();

				// 2. Su usuario. Los roles caen por la cascada de usuario_rol.
				if (usuario is not null)
				{
					await _unitOfWork.Usuarios.EliminarAsync(usuario.Id);
					await _unitOfWork.GuardarCambiosAsync();
				}

				// 3. Sus licencias.
				var licencias = await _unitOfWork.Licencias.BuscarLicenciasDeDocenteAsync(unDocente.Id);
				_unitOfWork.Licencias.EliminarRango(licencias);
				await _unitOfWork.GuardarCambiosAsync();

				// 4. El legajo. Sus puestos caen por FK_PUESTO_DOCENTE, que ya es Cascade.
				await _unitOfWork.Docentes.EliminarAsync(unDocente.Id);
				await _unitOfWork.GuardarCambiosAsync();

				await _unitOfWork.CommitTransactionAsync();

				_logger.LogInformation($"Docente {unDocente.Id} eliminado: {divisiones.Count} divisiones quedaron sin preceptor, {licencias.Count} licencias borradas.");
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

	/// <summary>
	/// Qué destruiría eliminar este docente, y qué lo impide si algo lo impide.
	/// </summary>
	/// <remarks>
	/// Lectura <strong>con</strong> guarda de permiso, misma asimetría deliberada frente a las lecturas abiertas
	/// de <c>Core</c> que las de alumno, división y curso: existe sólo para servir al borrado.
	///
	/// <strong>No</strong> informa cuántas planillas firmó, y es una decisión. Contarlas exigiría una
	/// consulta que filtre <c>planilla_asistencia</c> por <c>preceptor_id</c>, y esa columna se quedó
	/// sin índice cuando la migración se llevó <c>FK_PLANILLA_ASISTENCIA_DOCENTE</c>: sería un recorrido
	/// de tabla entera para una cifra decorativa de un diálogo. Que las planillas conservan la firma es
	/// un hecho fijo de la operación, así que el diálogo lo dice sin número.
	/// </remarks>
	public async Task<ImpactoEliminacionDocenteResponse> ConsultarImpactoEliminacionDocenteAsync(DocenteIDRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			var catedras = await _unitOfWork.Catedras.CatedrasSegunDocenteAsync(unDocente.Id);
			var designaciones = catedras.SelectMany(x => x.SituacionesRevista)
										.Where(x => x.DocenteID.Equals(unDocente.Id))
										.ToList();

			var divisiones = await _unitOfWork.Divisiones.BuscarPorPreceptorAsync(unDocente.Id);
			var licencias = await _unitOfWork.Licencias.BuscarLicenciasDeDocenteAsync(unDocente.Id);
			var usuario = await _unitOfWork.Usuarios.BuscarPorDocenteAsync(unDocente.Id);

			var esElUltimoAdministrador = usuario is not null
									   && usuario.Roles.Any(x => x.Id == Rol.Admin.Id)
									   && await _unitOfWork.Usuarios.ContarUsuariosConRolAsync(Rol.Admin.Id) <= 1;

			return new ImpactoEliminacionDocenteResponse(
				DesignacionesVigentes: designaciones.Count(x => x.EsCargoVigente()),
				DesignacionesCerradas: designaciones.Count(x => !x.EsCargoVigente()),
				DivisionesQueQuedanSinPreceptor: divisiones.Count,
				Licencias: licencias.Count,
				TieneUsuario: usuario is not null,
				EsElUltimoAdministrador: esElUltimoAdministrador);
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Puestos
	public async Task<IReadOnlyCollection<PuestoResponse>> ListarPuestosDocentesAsync(DocenteIDRequest request)
	{
		try
		{
			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			return unDocente.Puestos
				.Select(x =>
					new PuestoResponse(
						PuestoID: x.Id,
						Estado: x.Estado.ToString(),
						Posicion: x.Posicion.ToString(),
						EsEventual: x.EsEventual,
						FechaInicio: x.Periodo.FechaInicio,
						FechaFin: x.Periodo.FechaFin,
						Activo: x.EstaActivo()))
				.ToList();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task AgregarPuestoDocenteAsync(RegistrarPuestoDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);
			unDocente.AsignarCargoDocente(
				request.Posicion,
				request.Estado,
				request.FechaInicio,
				request.FechaFin);

			_unitOfWork.Docentes.Modificar(unDocente);

			await _unitOfWork.GuardarCambiosAsync();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task EditarPuestoDocenteAsync(EditarPuestoDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);
			unDocente.ModificarCargoDocente(
				request.PuestoID,
				request.Posicion,
				request.FechaInicio,
				request.FechaFin);

			_unitOfWork.Docentes.Modificar(unDocente);

			await _unitOfWork.GuardarCambiosAsync();
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task ActivarPuestoDocenteAsync(ActivarPuestoDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);
			unDocente.ActivarCargoDocente(request.PuestoID);

			_logger.LogInformation($"\nActivando puesto docente...\nPuestoID: {request.PuestoID}");

			_unitOfWork.Docentes.Modificar(unDocente);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} registro modificado correctamente en el docente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task RevocarPuestoDocenteAsync(RevocarPuestoDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);

			// Lo que se apoya en el cargo vive en otros agregados: revocarlo dejaba a un preceptor
			// sin puesto a cargo de su división, o a un profesor sin puesto designado en sus cátedras.
			var posicion = unDocente.Puestos.FirstOrDefault(x => x.Id == request.PuestoID)?.Posicion;
			if (posicion == Posicion.Preceptor)
			{
				var divisiones = await _unitOfWork.Divisiones.BuscarPorPreceptorAsync(unDocente.Id);
				if (divisiones.Count > 0)
				{
					throw new RevocacionDePuestoDePreceptorEnUsoException();
				}
			}

			if (posicion == Posicion.Profesor)
			{
				var catedras = await _unitOfWork.Catedras.CatedrasSegunDocenteAsync(unDocente.Id);
				var vigentes = catedras.SelectMany(x => x.SituacionesRevista)
									   .Any(x => x.DocenteID.Equals(unDocente.Id) && x.EsCargoVigente());
				if (vigentes)
				{
					throw new RevocacionDePuestoDeProfesorEnUsoException();
				}
			}

			unDocente.RescindirCargoDocente(request.PuestoID, request.FechaFin);

			_logger.LogInformation($"\nRevocando puesto docente...\nPuestoID: {request.PuestoID}");

			_unitOfWork.Docentes.Modificar(unDocente);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} registro modificado correctamente en el docente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}

	public async Task EliminarPuestoDocenteAsync(EliminarPuestoDocenteRequest request)
	{
		try
		{
			_sesion.Exigir(Permiso.GestionarDocentes);

			var unDocente = await BuscarDocentePorIDAsync(request.DocenteID);
			unDocente.EliminarCargoDocente(request.PuestoID);

			var log = $"\nEliminando puesto docente...\nPuestoID: {request.PuestoID}";
			_logger.LogInformation(log);

			_unitOfWork.Docentes.Modificar(unDocente);
			var result = await _unitOfWork.GuardarCambiosAsync();

			_logger.LogInformation($"{result} registro modificado correctamente en el docente.");
		}
		catch (Exception ex)
		{
			_logger.LogDebug($"\nExcepción generada: {ex.DetalleTecnico()}\n");
			throw;
		}
	}
	#endregion

	#region Proyecciones
	private static LegajoDocenteResponse ALegajoDocenteResponse(Docente docente) =>
		ALegajoDocenteResponse(docente, enLicencia: false);

	private static LegajoDocenteResponse ALegajoDocenteResponse(Docente docente, bool enLicencia) =>
		new(DocenteID: docente.Id,
			NombreCompleto: docente.DatosPersonales.NombreCompleto(),
			DNI: docente.DatosPersonales.Documento,
			CUIL: docente.CUIL,
			Legajo: docente.Legajo,
			FechaInicio: docente.Periodo.FechaInicio,
			FechaFin: docente.Periodo.FechaFin,
			Activo: docente.Activo,
			Puestos: PuestosEnIndice(docente),
			EnLicencia: enLicencia);

	// Un puesto pendiente se lista aunque su inicio sea futuro: es lo que el índice marca para atender.
	private static IReadOnlyCollection<PuestoEnIndiceResponse> PuestosEnIndice(Docente docente) =>
		docente.Puestos
			.Where(x => x.EstaEnEjercicio() || x.EstaPendienteDeActivar() || x.EstaPendienteAFuturo())
			.Select(x => new PuestoEnIndiceResponse(x.Posicion.ToString(), x.Estado.ToString()))
			.ToList();
	#endregion
}
