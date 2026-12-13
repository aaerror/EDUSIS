using Domain.Catedras.SituacionesRevista;

namespace Domain.Licencias;

/// <summary>
/// Régimen de licencias bajo el que se concede una licencia: decide los plazos de
/// <see cref="PlazoLegal"/>.
/// </summary>
/// <remarks>
/// Se fija al solicitar (y al corregir la solicitud) y queda guardado en la licencia: si el docente
/// cambia de cargo después, la licencia conserva los plazos con que se concedió.
/// </remarks>
public enum Regimen
{
	/// <summary>Ley 4356 y Ley 9905: todo el personal, salvo quien sólo revista como suplente.</summary>
	General,

	/// <summary>Ley 9018: topes menores de enfermedad, matrimonio y fallecimiento.</summary>
	Suplente
}

public static class Regimenes
{
	/// <summary>
	/// Régimen que corresponde al cargo de mayor jerarquía del docente al iniciar la licencia.
	/// </summary>
	/// <remarks>
	/// Las licencias alcanzan a todo el personal: sin designación vigente en cátedras (un preceptor,
	/// un directivo, un docente todavía sin designar) rige el régimen general. Sólo restringe quien
	/// revista únicamente como suplente.
	/// </remarks>
	public static Regimen Segun(Cargo? cargoDeMayorJerarquia) =>
		cargoDeMayorJerarquia == Cargo.Suplente ? Regimen.Suplente : Regimen.General;
}
