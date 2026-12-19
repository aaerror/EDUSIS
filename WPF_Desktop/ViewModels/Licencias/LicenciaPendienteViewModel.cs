using Domain.Shared;
using CommunityToolkit.Mvvm.ComponentModel;
using Core.ServicioLicencias.DTOs.Responses;
using Core.ServicioLicencias;
using System;

namespace WPF_Desktop.ViewModels.Licencias;

/// <summary>
/// Una fila de la bandeja de pendientes. Sólo se lee: la decisión se toma desde la bandeja, y lo
/// único que se escribe (la observación) vive en <see cref="LicenciasPendientesViewModel"/>.
/// </summary>
internal sealed class LicenciaPendienteViewModel : ObservableObject
{
	public Guid LicenciaID { get; }
	public Guid DocenteID { get; }
	public string Docente { get; }
	public string Denominacion { get; }
	public int Dias { get; }
	public DateTime FechaInicio { get; }
	public DateTime? FechaFin { get; }
	public string? Observacion { get; }

	/// <summary>Si la decide sólo Secretaría Académica: define qué permiso piden aprobar y rechazar.</summary>
	public bool ResolucionAcademica { get; }


	public LicenciaPendienteViewModel(LicenciaPendienteResponse response)
	{
		var articulo = ArticulosDeLicencia.De(response.Articulo);

		LicenciaID = response.LicenciaID;
		DocenteID = response.DocenteID;
		Docente = response.Docente;
		Denominacion = articulo?.Denominacion ?? response.Articulo;
		ResolucionAcademica = articulo?.ResolucionAcademica ?? false;
		Dias = response.Dias;
		FechaInicio = response.FechaInicio;
		FechaFin = response.FechaFin;
		Observacion = response.Observacion;
	}

	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{Docente}, {Denominacion}, desde el {FechaInicio.EnFormatoCorto()}";
}
