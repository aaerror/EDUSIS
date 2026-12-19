using CommunityToolkit.Mvvm.ComponentModel;
using Core.ServicioDocentes.DTOs.Responses;
using System;
using System.Collections.Generic;
using System.Linq;

namespace WPF_Desktop.ViewModels.Docentes;

/// <summary>
/// Una alerta del panel de Docentes (UI-84): qué pasa, a cuántos docentes y a cuáles. Aplicarla
/// filtra el índice con <see cref="Docentes"/>.
/// </summary>
/// <remarks>
/// <see cref="Clave"/> identifica el tipo de alerta entre recargas: después de desafectar o
/// reactivar el índice se recarga, y la alerta aplicada se vuelve a buscar por clave para no
/// perder el filtro.
/// </remarks>
internal sealed partial class AlertaDocentesViewModel : ObservableObject
{
	public string Clave { get; }
	public string Leyenda { get; }
	public string Detalle { get; }
	public bool EsUrgente { get; }
	public IReadOnlySet<Guid> Docentes { get; }
	public int Cantidad => Docentes.Count;

	/// <summary>Si es la que filtra el índice. La escribe sólo la pantalla, al cambiar la aplicada.</summary>
	[ObservableProperty]
	private bool _estaAplicada;

	private AlertaDocentesViewModel(string clave, string leyenda, string detalle, bool esUrgente, IEnumerable<Guid> docentes)
	{
		Clave = clave;
		Leyenda = leyenda;
		Detalle = detalle;
		EsUrgente = esUrgente;
		Docentes = docentes.ToHashSet();
	}

	/// <summary>
	/// Las alertas con al menos un docente, las urgentes primero. Una alerta en cero no se muestra:
	/// el panel sólo enseña lo que hay que atender.
	/// </summary>
	public static IReadOnlyList<AlertaDocentesViewModel> Desde(AlertasDocentesResponse alertas)
	{
		var todas = new[]
		{
			new AlertaDocentesViewModel("PendientesDeActivar", "Puesto pendiente de activar",
				"Puestos cuyo inicio ya llegó y siguen pendientes: hay que activarlos o, si vencieron sin tomar posesión, eliminarlos.",
				esUrgente: true, alertas.PuestosPendientesDeActivar),
			new AlertaDocentesViewModel("LicenciasVencidas", "Licencia vencida sin reintegro",
				"Licencias aprobadas cuya fecha de fin ya pasó: falta registrar el reintegro o la prórroga.",
				esUrgente: true, alertas.LicenciasVencidas),
			new AlertaDocentesViewModel("SinPuesto", "Sin puesto",
				"Docentes activos sin ningún puesto pendiente ni en ejercicio.",
				esUrgente: true, alertas.SinPuesto),
			new AlertaDocentesViewModel("LicenciasPorVencer", "Licencia por vencer",
				$"Licencias aprobadas que terminan en los próximos {alertas.DiasDeAvisoDeVencimiento} días.",
				esUrgente: false, alertas.LicenciasPorVencer),
			new AlertaDocentesViewModel("PendientesAFuturo", "Puesto pendiente a futuro",
				"Puestos pendientes con inicio posterior a hoy: todavía no corresponde activarlos.",
				esUrgente: false, alertas.PuestosPendientesAFuturo),
			new AlertaDocentesViewModel("ProximosAJubilarse", "Próximo a jubilarse",
				$"Docentes que cumplen la edad jubilatoria en los próximos {alertas.MesesDeAvisoDeJubilacion} meses, o ya la cumplieron.",
				esUrgente: false, alertas.ProximosAJubilarse),
		};

		return todas.Where(x => x.Cantidad > 0).ToList();
	}

	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{Leyenda}: {Cantidad}";
}
