using Domain.Licencias.Exceptions;

namespace Domain.Licencias;

/// <summary>
/// Servicio de dominio: topes que suman todas las licencias de un docente y que, por eso, no puede
/// validar una <see cref="Licencia"/> sola.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Tope anual</strong> (<see cref="PlazoLegal.TopeAnual"/>): por año calendario, con el
/// cómputo del artículo. Una licencia que cruza el año reparte sus días entre los dos.
/// </para>
/// <para>
/// <strong>Largo tratamiento</strong>: hasta <see cref="TopeDeLargoTratamiento"/> días acumulados.
/// El acumulado se reinicia cuando pasan <see cref="AniosDeEsperaDeLargoTratamiento"/> años sin
/// licencia de largo tratamiento: cuentan las que terminaron dentro de los tres años anteriores al
/// inicio de la nueva.
/// </para>
/// <para>
/// Cuentan las licencias que ocupan su período (<see cref="Licencia.OcupaSuPeriodo"/>): las
/// pendientes también, así dos solicitudes que juntas superan el tope chocan al cargarse.
/// </para>
/// <para>
/// <strong>Régimen de suplentes</strong>: lo decide el <see cref="Licencia.Regimen"/> de la licencia
/// que se valida. Corto y largo tratamiento suman a un único tope anual
/// (<see cref="PlazoLegal.TopeDeEnfermedadDeSuplente"/>) y el acumulado de largo tratamiento no
/// aplica: el suplente nunca llega a él.
/// </para>
/// </remarks>
public static class TopesDeLicencia
{
	public const int TopeDeLargoTratamiento = 730;
	public const int AniosDeEsperaDeLargoTratamiento = 3;

	/// <summary>
	/// Valida <paramref name="licencia"/> contra las demás del mismo docente. La propia licencia, si
	/// viene entre <paramref name="licenciasDelDocente"/> (modificación o prórroga), no se cuenta dos
	/// veces.
	/// </summary>
	/// <exception cref="TopeAnualDeLicenciaExcedidoException">Se supera el tope anual del artículo.</exception>
	/// <exception cref="TopeDeLargoTratamientoExcedidoException">Se superan los 730 días acumulados.</exception>
	public static void Validar(Licencia licencia, IEnumerable<Licencia> licenciasDelDocente)
	{
		if (licencia is null)
		{
			throw new ArgumentNullException(nameof(licencia), "Se debe indicar la licencia a validar.");
		}

		if (licenciasDelDocente is null)
		{
			throw new ArgumentNullException(nameof(licenciasDelDocente), "Se deben indicar las licencias del docente.");
		}

		if (licencia.EsIndefinida())
		{
			return;
		}

		var otras = licenciasDelDocente
			.Where(x => x.Id != licencia.Id
				&& x.DocenteID == licencia.DocenteID
				&& SumanAlMismoTope(licencia, x)
				&& x.OcupaSuPeriodo()
				&& !x.EsIndefinida())
			.ToList();

		ValidarTopeAnual(licencia, otras);
		ValidarLargoTratamiento(licencia, otras);
	}

	/// <summary>
	/// Si los días de <paramref name="otra"/> cuentan para el tope de <paramref name="licencia"/>: el
	/// mismo artículo, o para un suplente, cualquier enfermedad.
	/// </summary>
	private static bool SumanAlMismoTope(Licencia licencia, Licencia otra) =>
		otra.Articulo == licencia.Articulo
		|| (licencia.Regimen == Regimen.Suplente && EsEnfermedad(licencia.Articulo) && EsEnfermedad(otra.Articulo));

	private static bool EsEnfermedad(Articulo articulo) =>
		articulo is Articulo.EnfermedadCortoTratamiento or Articulo.EnfermedadLargoTratamiento;

	private static void ValidarTopeAnual(Licencia licencia, IReadOnlyCollection<Licencia> otras)
	{
		var plazo = licencia.PlazoLegal;
		if (plazo.TopeAnual is not { } tope)
		{
			return;
		}

		var inicio = licencia.Periodo.FechaInicio.Date;
		var fin = licencia.Periodo.FechaFin!.Value.Date;

		for (var anio = inicio.Year; anio <= fin.Year; anio++)
		{
			var tomados = DiasEnElAnio(licencia, anio) + otras.Sum(x => DiasEnElAnio(x, anio));
			if (tomados > tope)
			{
				throw new TopeAnualDeLicenciaExcedidoException(plazo, anio);
			}
		}
	}

	private static void ValidarLargoTratamiento(Licencia licencia, IReadOnlyCollection<Licencia> otras)
	{
		if (licencia.Articulo != Articulo.EnfermedadLargoTratamiento || licencia.Regimen == Regimen.Suplente)
		{
			return;
		}

		var desde = licencia.Periodo.FechaInicio.Date.AddYears(-AniosDeEsperaDeLargoTratamiento);
		var acumulado = licencia.Dias + otras
			.Where(x => x.Periodo.FechaFin!.Value.Date >= desde)
			.Sum(x => x.Dias);

		if (acumulado > TopeDeLargoTratamiento)
		{
			throw new TopeDeLargoTratamientoExcedidoException(acumulado - licencia.Dias);
		}
	}

	private static int DiasEnElAnio(Licencia licencia, int anio)
	{
		var inicio = Max(licencia.Periodo.FechaInicio.Date, new DateTime(anio, 1, 1));
		var fin = Min(licencia.Periodo.FechaFin!.Value.Date, new DateTime(anio, 12, 31));

		return licencia.PlazoLegal.DiasEntre(inicio, fin);
	}

	private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
	private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
