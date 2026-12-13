using Core.Shared.Catalogos;

namespace WPF_Desktop.Shared;

/// <summary>
/// Cómo se dice un grado en pantalla.
/// </summary>
/// <remarks>
/// <para>
/// EL SÍMBOLO DE GRADO ESTABA PEGADO A UNA PALABRA QUE YA ERA EL ORDINAL. El grado viaja como el
/// nombre del miembro del enum (<c>Primero</c>, <c>Segundo</c>…), y diecisiete lugares le
/// concatenaban el símbolo —<c>$"{ Curso }° año"</c>, <c>StringFormat={}{0}° Año</c>— y el
/// resultado que leía el usuario era "Primero° año" y "Primero° PRIMARIA · DIVISIONES".
/// </para>
/// <para>
/// El texto correcto lo declara el propio enum con su <c>DescriptionAttribute</c> ("1° Año"), y lo
/// lee <see cref="Catalogo.DescribirGrado"/> en <c>Core</c>, la misma lectura que usan los
/// documentos: la pantalla no tiene tabla de equivalencias propia.
/// </para>
/// </remarks>
internal static class Grados
{
	/// <summary>"1° Año" a partir del nombre del miembro del enum, que es lo que guardan los ViewModels.</summary>
	/// <returns>Cadena vacía si el nombre no es un grado: en pantalla es un hueco, no una excepción.</returns>
	public static string Decir(string? nombre) =>
		Catalogo.DescribirGrado(nombre);

	/// <summary>
	/// El curso en una miga: "1° AÑO · SECUNDARIA". Único texto del curso para todo el drill-down de
	/// Cursos; cada pantalla lo armaba a su manera y convivían "PRIMERO AÑO", "1° AÑO · SECUNDARIA"
	/// y "PRIMERO AÑO DE SECUNDARIA".
	/// </summary>
	public static string DecirCurso(string? grado, string? nivelEducativo) =>
		$"{Decir(grado)} · {nivelEducativo}".ToUpper();
}
