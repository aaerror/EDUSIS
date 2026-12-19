using Domain.Shared;
using CommunityToolkit.Mvvm.ComponentModel;
using Core.ServicioLicencias;
using Core.ServicioLicencias.DTOs.Responses;
using System.ComponentModel.DataAnnotations;
using System;

namespace WPF_Desktop.ViewModels.Docentes.Licencias;

internal partial class LicenciaViewModel : ObservableValidator
{
	#region Response
	private readonly LicenciaResponse? _licenciaResponse;
	#endregion

	[ObservableProperty]
	private Guid _licenciaID = Guid.Empty;

	// Igual que en el puesto: sin ErrorMessage el motivo sale en inglés, y ahora se lee debajo
	// del campo.
	// El nombre del artículo, que es lo que viaja en los requests; su plazo legal lo da
	// ArticulosDeLicencia. El combo lo elige por SelectedValuePath. Nulo mientras no se eligió.
	[Required(ErrorMessage = "Se debe elegir el artículo de la licencia.")]
	[NotifyDataErrorInfo]
	[NotifyPropertyChangedFor(nameof(Denominacion))]
	[NotifyPropertyChangedFor(nameof(ReferenciaLegal))]
	[NotifyPropertyChangedFor(nameof(AdmiteIndefinida))]
	[NotifyPropertyChangedFor(nameof(TieneDiasFijos))]
	[NotifyPropertyChangedFor(nameof(ResolucionAcademica))]
	[ObservableProperty]
	private string? _articulo;

	// Sin EnumDataType: el estado no lo carga el usuario (lo decide el circuito de aprobación) y
	// el que llega del response lo validó el dominio.
	[Required(ErrorMessage = "Se debe indicar el estado de la licencia.")]
	[NotifyDataErrorInfo]
	[NotifyPropertyChangedFor(nameof(EtiquetaEstado))]
	[NotifyPropertyChangedFor(nameof(EstaAprobada))]
	[ObservableProperty]
	private string _estado = string.Empty;

	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe ingresar la cantidad de días de licencia.")]
	// 730 es el tope más largo del catálogo (enfermedad de largo tratamiento); el de cada artículo
	// lo valida el dominio al guardar.
	[Range(0, 730, ErrorMessage = "La cantidad de días de licencia no puede superar los 730.")]
	[RegularExpression(@"^(\d){1,3}$", ErrorMessage = "Formato inválido. La cantidad de días debe ser un número.", MatchTimeoutInMilliseconds = 2000)]
	[NotifyPropertyChangedFor(nameof(FechaFin))]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private int _dias;

	[ObservableProperty]
	private bool _esIndefinida;

	[Required(ErrorMessage = "Se debe ingresar la fecha de inicio de la licencia.")]
	[DataType(DataType.Date, ErrorMessage = "Formato inválido. Se debe ingresar una fecha en el siguiente formato dd/mm/aaaa.")]
	// Sin validación de fecha futura: es regla del dominio y la informa al guardar
	// (FechaDeInicioDeLicenciaFuturaException). Repetirla acá dejaba dos reglas que podían divergir.
	[NotifyPropertyChangedFor(nameof(FechaFin))]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private DateTime _fechaInicio = DateTime.Today;

	[ObservableProperty]
	public DateTime? _fechaFin;

	// El régimen (general o suplente) cambia los plazos de enfermedad, matrimonio y fallecimiento. Lo
	// resuelve Core con los cargos del docente a la fecha de inicio; mientras no llega, el general.
	[NotifyPropertyChangedFor(nameof(ReferenciaLegal))]
	[NotifyPropertyChangedFor(nameof(AdmiteIndefinida))]
	[NotifyPropertyChangedFor(nameof(TieneDiasFijos))]
	[ObservableProperty]
	private string _regimen = RegimenesDeLicencia.General;

	[MaxLength(250, ErrorMessage = "El detalle de observación es muy extensa.")]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private string? _observacion = string.Empty;


	public LicenciaViewModel()
	{
		Estado = "Pendiente";
		EsIndefinida = false;

		// EsIndefinida ya nace en false, así que la asignación de arriba no dispara
		// OnEsIndefinidaChanged: sin esto el alta arrancaba con 0 días y sin fecha de fin en
		// una licencia que no es indefinida.
		Dias = 1;
	}

	public LicenciaViewModel(LicenciaResponse licenciaResponse)
		: this()
	{
		if (licenciaResponse is null)
		{
			throw new ArgumentNullException(nameof(licenciaResponse), "No se puede mostrar la licencia sin los datos que devuelve Core.");
		}

		_licenciaResponse = licenciaResponse;

		LicenciaID = _licenciaResponse.LicenciaID;
		// Antes del artículo, para que el plazo que propone sea el del régimen con que se guardó.
		Regimen = _licenciaResponse.Regimen;
		Articulo = _licenciaResponse.Articulo;
		Estado = _licenciaResponse.Estado;
		FechaInicio = _licenciaResponse.FechaInicio;
		FechaFin = _licenciaResponse.FechaFin;
		EsIndefinida = !_licenciaResponse.FechaFin.HasValue;
		Dias = _licenciaResponse.Dias;
		// Después de Dias: OnDiasChanged recalcula el fin desde el inicio, y en una licencia ya
		// guardada manda el que viene de la base (una finalizada antes de tiempo no es
		// inicio + días − 1 si se guardó con la cuenta anterior).
		FechaFin = _licenciaResponse.FechaFin;
		Observacion = _licenciaResponse.Observacion;
		Vencida = _licenciaResponse.Vencida;
	}


	#region Plazo legal
	private ArticuloDeLicenciaResponse? Plazo =>
		ArticulosDeLicencia.De(Articulo, Regimen);

	/// <summary>Nombre legal del artículo, para el listado y los diálogos.</summary>
	public string Denominacion =>
		Plazo?.Denominacion ?? string.Empty;

	/// <summary>Norma y plazo del artículo elegido, como ayuda debajo del selector.</summary>
	public string ReferenciaLegal => Plazo switch
	{
		null => string.Empty,
		{ PlazoFijo: true } p => $"{p.Norma} · {p.Dias} {p.Unidad}",
		{ PlazoMaximo: true } p => $"{p.Norma} · hasta {p.Dias} {p.Unidad}",
		var p => $"{p.Norma} · sin plazo fijo"
	};

	public bool AdmiteIndefinida =>
		Plazo?.AdmiteIndefinida ?? false;

	public bool TieneDiasFijos =>
		Plazo?.PlazoFijo ?? false;

	/// <summary>Si la decide sólo Secretaría Académica (exámenes, estudio encomendado, otras causas).</summary>
	public bool ResolucionAcademica =>
		Plazo?.ResolucionAcademica ?? false;

	// Al elegir el artículo se ajusta lo que la norma ya decide: los días de un plazo fijo y la
	// fecha de fin de uno que no admite quedar indefinido. El dominio igual lo valida al guardar.
	partial void OnArticuloChanged(string? value) =>
		AplicarPlazo();

	// Un suplente tiene 6 días de matrimonio y no 15: si el régimen llega después de elegir el
	// artículo, los días fijos se vuelven a proponer.
	partial void OnRegimenChanged(string value) =>
		AplicarPlazo();

	private void AplicarPlazo()
	{
		if (Plazo is not { } plazo)
		{
			return;
		}

		if (!plazo.AdmiteIndefinida)
		{
			EsIndefinida = false;
		}

		if (plazo.PlazoFijo)
		{
			Dias = plazo.Dias;
		}

		// El artículo puede cambiar el cómputo (corridos o hábiles) con los mismos días.
		RecalcularFechaFin();
	}
	#endregion

	#region Licencia aprobada
	/// <summary>Aprobada, con la fecha de fin pasada y sin finalizar: espera que se registre el reintegro.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(EtiquetaEstado))]
	private bool _vencida;

	/// <summary>Lo que dice la insignia del listado: el estado, salvo la activa vencida.</summary>
	public string EtiquetaEstado =>
		Vencida ? "Vencida" : Estado;

	/// <summary>Aprobada y sin finalizar, vencida o no: admite reintegro, prórroga y cambio de duración.</summary>
	public bool EstaAprobada =>
		Estado.Equals(EstadosDeLicencia.Activa);
	#endregion

	partial void OnEsIndefinidaChanged(bool value) =>
		Dias = value ? 0 : 1;

	partial void OnDiasChanged(int value) =>
		RecalcularFechaFin();

	// NotifyPropertyChangedFor(FechaFin) sólo avisa; no recalcula. Sin esto, mover la fecha de
	// inicio dejaba a la vista la fecha de fin calculada con la anterior.
	partial void OnFechaInicioChanged(DateTime value) =>
		RecalcularFechaFin();

	// La fecha de fin es el último día de licencia y la calcula el plazo del artículo, la misma
	// cuenta que el dominio: inicio + días − 1 en días corridos, saltando fines de semana en
	// hábiles. Sin artículo elegido se muestra en días corridos.
	private void RecalcularFechaFin() =>
		FechaFin = Dias > 0
			? ArticulosDeLicencia.UltimoDia(Articulo, FechaInicio, Dias)
			: null;

	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{Denominacion}, desde el {FechaInicio.EnFormatoCorto()}, {EtiquetaEstado}";
}