using Domain.Cursantes.Exceptions;
using Domain.Shared;
using System.Text.RegularExpressions;

namespace Domain.Cursantes;

public class CicloLectivo : ValueObject
{
	public string Periodo { get; private set; }


	#region CONSTRUCTOR
	private CicloLectivo(string periodo)
	{
		if (string.IsNullOrWhiteSpace(periodo))
		{
			throw new SinDatosCicloLectivoException();
		}

		if (!Regex.IsMatch(periodo, @"^(\d){4}$", RegexOptions.None))
		{
			throw new CicloLectivoInvalidoException(periodo);
		}

		Periodo = periodo;
	}

	public static CicloLectivo Crear(string periodo)
	{
		return new(periodo);
	}

	/// <summary>
	/// Ciclo lectivo al que pertenece una fecha: el de su año calendario, porque las clases empiezan
	/// en marzo y terminan en diciembre.
	/// </summary>
	public static CicloLectivo DeFecha(DateTime fecha) =>
		new(fecha.Year.ToString("D4"));
	#endregion

	public int Año => int.Parse(Periodo);

	public bool AñoEnCurso() => Año == Reloj.Hoy.Year;

	public override IEnumerable<object> GetEqualityCommponents()
	{
		yield return Periodo;
	}
}