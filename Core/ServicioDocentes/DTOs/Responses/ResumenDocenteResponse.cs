using Core.ServicioCatedras.DTOs.Responses;
using Core.ServicioLicencias.DTOs.Responses;

namespace Core.ServicioDocentes.DTOs.Responses;

/// <summary>
/// La situación laboral del docente en sólo lectura: puestos, licencias en curso, designaciones
/// vigentes con su carga horaria y la cuenta de usuario.
/// </summary>
/// <remarks>
/// <para>
/// Es un modelo de lectura que cruza cuatro agregados (<c>Docente</c>, <c>Licencia</c>,
/// <c>Catedra</c>, <c>Usuario</c>): antes cada dato estaba en una pantalla distinta y las cátedras, a
/// seis o siete saltos por Cursos.
/// </para>
/// <para>
/// <see cref="Licencias"/> trae las pendientes y las aprobadas sin finalizar (también las vencidas,
/// que esperan el reintegro): las rechazadas y finalizadas son historial y viven en Licencias.
/// <see cref="Cuenta"/> es <c>null</c> si el docente no tiene usuario.
/// </para>
/// </remarks>
public record ResumenDocenteResponse(
	Guid DocenteID,
	string Legajo,
	bool Activo,
	IReadOnlyCollection<PuestoResponse> Puestos,
	IReadOnlyCollection<LicenciaResponse> Licencias,
	IReadOnlyCollection<DesignacionDelDocenteResponse> Designaciones,
	CuentaDelDocenteResponse? Cuenta)
{
	/// <summary>Horas cátedra de todas las designaciones vigentes, esté o no frente al curso.</summary>
	public int HorasDesignadas => Designaciones.Sum(x => x.CargaHoraria);

	/// <summary>Horas cátedra de las cátedras donde está en funciones.</summary>
	public int HorasEnFunciones => Designaciones.Where(x => x.EnFunciones).Sum(x => x.CargaHoraria);
}

/// <summary>Una designación vigente del docente, con la cátedra rotulada y sus horarios.</summary>
public record DesignacionDelDocenteResponse(
	Guid CatedraID,
	string Materia,
	string Division,
	string Cargo,
	bool EnFunciones,
	DateTime FechaInicio,
	DateTime? FechaFin,
	int CargaHoraria,
	IReadOnlyCollection<HorarioResponse> Horarios);

/// <summary>La cuenta del docente: el nombre de usuario y la descripción de cada rol.</summary>
public record CuentaDelDocenteResponse(string Usuario, IReadOnlyCollection<string> Roles);
