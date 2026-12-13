namespace Domain.Licencias;

/// <summary>
/// Qué días cuenta la norma dentro del período de una licencia.
/// </summary>
public enum Computo
{
	/// <summary>Todos los días del período (Ley 4356, art. 25): la regla general.</summary>
	Corridos,

	/// <summary>
	/// Sólo los días hábiles, de lunes a viernes (Ley 4356, art. 15, exámenes).
	/// </summary>
	/// <remarks>
	/// Los feriados no se descuentan: el sistema no tiene calendario de feriados, así que una
	/// licencia que abarca uno termina un día hábil antes de lo que manda la norma.
	/// </remarks>
	Habiles
}

/// <summary>
/// Aritmética de días según el <see cref="Computo"/>. Los dos extremos del período son días de
/// licencia: un día de licencia empieza y termina el mismo día.
/// </summary>
public static class Computos
{
	// TODO: descontar feriados nacionales y provinciales en el cómputo de días hábiles.
	public static bool EsHabil(DateTime fecha) =>
		fecha.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

	/// <summary>
	/// Días que cuenta <paramref name="computo"/> entre <paramref name="inicio"/> y
	/// <paramref name="fin"/>, ambos incluidos. Cero si el fin es anterior al inicio.
	/// </summary>
	public static int Contar(this Computo computo, DateTime inicio, DateTime fin)
	{
		var desde = inicio.Date;
		var hasta = fin.Date;

		if (hasta < desde)
		{
			return 0;
		}

		if (computo == Computo.Corridos)
		{
			return (hasta - desde).Days + 1;
		}

		var dias = 0;
		for (var fecha = desde; fecha <= hasta; fecha = fecha.AddDays(1))
		{
			if (EsHabil(fecha))
			{
				dias++;
			}
		}

		return dias;
	}

	/// <summary>
	/// Último día de un período que empieza en <paramref name="inicio"/> y suma
	/// <paramref name="dias"/> días según <paramref name="computo"/>. En días hábiles, un inicio en
	/// fin de semana no cuenta: el primer día computado es el lunes siguiente.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="dias"/> no es positivo.</exception>
	public static DateTime UltimoDia(this Computo computo, DateTime inicio, int dias)
	{
		if (dias <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(dias), dias, "La cantidad de días de un período tiene que ser positiva.");
		}

		if (computo == Computo.Corridos)
		{
			return inicio.Date.AddDays(dias - 1);
		}

		var fecha = inicio.Date;
		var contados = EsHabil(fecha) ? 1 : 0;
		while (contados < dias)
		{
			fecha = fecha.AddDays(1);
			if (EsHabil(fecha))
			{
				contados++;
			}
		}

		return fecha;
	}

	/// <summary>
	/// Nombre de la unidad para mostrar el plazo ("días corridos", "días hábiles").
	/// </summary>
	public static string Unidad(this Computo computo) => computo switch
	{
		Computo.Habiles => "días hábiles",
		_ => "días corridos"
	};
}
