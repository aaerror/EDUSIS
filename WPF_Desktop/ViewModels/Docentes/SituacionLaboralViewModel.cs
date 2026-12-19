using Core.ServicioCatedras.DTOs.Responses;
using Core.ServicioDocentes.DTOs.Responses;
using Domain.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using WPF_Desktop.ViewModels.Docentes.Licencias;

namespace WPF_Desktop.ViewModels.Docentes;

/// <summary>
/// La situación laboral del docente en sólo lectura (UI-72): lo que antes estaba repartido entre
/// Puestos, Licencias, Usuarios y las cátedras de cada división.
/// </summary>
/// <remarks>
/// Proyección de <see cref="ResumenDocenteResponse"/> para el perfil: no edita nada. Cada dato
/// se corrige en su pantalla, que es donde vive la regla.
/// </remarks>
internal sealed class SituacionLaboralViewModel
{
	public SituacionLaboralViewModel(ResumenDocenteResponse resumen)
	{
		ArgumentNullException.ThrowIfNull(resumen);

		Legajo = resumen.Legajo;
		Estado = resumen.Activo ? "Activo" : "Desafectado";
		Cuenta = resumen.Cuenta is null
			? "Sin cuenta"
			: resumen.Cuenta.Roles.Count == 0
				? $"{resumen.Cuenta.Usuario} (sin rol)"
				: $"{resumen.Cuenta.Usuario} ({string.Join(", ", resumen.Cuenta.Roles)})";

		Puestos = resumen.Puestos.Select(x => new PuestoDeLaSituacion(
			Posicion: x.Posicion,
			Estado: x.Estado,
			Periodo: DescribirPeriodo(x.FechaInicio, x.FechaFin),
			Eventual: x.EsEventual ? "Eventual" : string.Empty)).ToList();

		Licencias = resumen.Licencias.Select(x => new LicenciaViewModel(x)).ToList();

		Designaciones = resumen.Designaciones.Select(x => new DesignacionDeLaSituacion(
			Division: x.Division,
			Materia: x.Materia,
			Cargo: x.Cargo,
			Funciones: x.EnFunciones ? "En funciones" : "Sin funciones",
			Horas: x.CargaHoraria,
			Horarios: DescribirHorarios(x.Horarios))).ToList();

		CargaHoraria = resumen.Designaciones.Count == 0
			? "Sin designaciones vigentes"
			: $"{resumen.HorasDesignadas} horas cátedra designadas, {resumen.HorasEnFunciones} en funciones";
	}

	public string Legajo { get; }
	public string Estado { get; }
	public string Cuenta { get; }
	public string CargaHoraria { get; }
	public IReadOnlyList<PuestoDeLaSituacion> Puestos { get; }
	public IReadOnlyList<LicenciaViewModel> Licencias { get; }
	public IReadOnlyList<DesignacionDeLaSituacion> Designaciones { get; }

	private static string DescribirPeriodo(DateTime inicio, DateTime? fin) =>
		fin.HasValue ? $"{inicio.EnFormatoCorto()} al {fin.Value.EnFormatoCorto()}" : $"Desde el {inicio.EnFormatoCorto()}";

	/// <summary>"Lun 07:30–08:10 · Mié 09:00–09:40". El día llega como nombre del enumerado, sin acento.</summary>
	private static string DescribirHorarios(IReadOnlyCollection<HorarioResponse> horarios) =>
		horarios.Count == 0
			? "Sin horarios"
			: string.Join(" · ", horarios.Select(h => $"{AbreviarDia(h.Dia)} {h.HoraInicio:HH\\:mm}–{h.HoraFin:HH\\:mm}"));

	private static string AbreviarDia(string dia) => dia switch
	{
		"Lunes" => "Lun",
		"Martes" => "Mar",
		"Miercoles" => "Mié",
		"Jueves" => "Jue",
		"Viernes" => "Vie",
		"Sabado" => "Sáb",
		"Domingo" => "Dom",
		_ => dia
	};
}

internal sealed record PuestoDeLaSituacion(string Posicion, string Estado, string Periodo, string Eventual)
{
	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{Posicion}, {Estado}";
}

internal sealed record DesignacionDeLaSituacion(string Division, string Materia, string Cargo, string Funciones, int Horas, string Horarios)
{
	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{Materia}, {Division}, {Cargo}";
}
