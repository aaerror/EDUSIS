namespace EDUSIS.TestSupport;

/// <summary>
/// Genera CUIL válidos para un documento: el cuerpo es el documento y el verificador sale del
/// módulo 11, como lo exige <c>Docente</c>.
/// </summary>
/// <remarks>
/// Es un cálculo independiente del de <c>Docente</c> (que es privado): si los dos divergieran, las
/// pruebas que construyen docentes fallarían en lugar de validar contra el mismo error. Cuando el
/// prefijo pedido no tiene verificador (resto 10), usa 23, como hace AFIP.
/// </remarks>
public static class Cuiles
{
	private static readonly int[] Pesos = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };

	public static string Para(string documento, string prefijo = "20")
	{
		var base10 = prefijo + documento.PadLeft(8, '0');
		var verificador = Verificador(base10);

		if (verificador < 0)
		{
			base10 = "23" + documento.PadLeft(8, '0');
			verificador = Verificador(base10);
		}

		return base10 + verificador;
	}

	private static int Verificador(string base10)
	{
		var suma = 0;

		for (var i = 0; i < Pesos.Length; i++)
		{
			suma += (base10[i] - '0') * Pesos[i];
		}

		var resto = 11 - suma % 11;

		return resto switch
		{
			11 => 0,
			10 => -1,
			_ => resto
		};
	}
}
