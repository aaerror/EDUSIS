namespace Core.ServicioCatedras.DTOs.Responses;

/// <summary>
/// Una cátedra sin nadie frente al curso, con lo que hace falta para resolverla y para saltar a sus
/// designaciones.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="CursoID"/> y <see cref="MateriaID"/> viajan porque la pantalla de situación de revista
/// se abre con la materia elegida (curso, materia y descripción) además de la cátedra: sin ellos el
/// listado no podría ofrecer el salto. <see cref="Grado"/> y <see cref="NivelEducativo"/> (nombres
/// del enumerado) completan el curso elegido que leen las pantallas a las que se vuelve desde ahí.
/// </para>
/// <para>
/// <see cref="Ocupante"/> es el titular o interino vigente y <see cref="Suplente"/> el suplente
/// vigente que lo reemplaza, salvo que esté de licencia: entonces viaja nulo, porque no se lo puede
/// poner en funciones. Las tres combinaciones dicen qué falta: ninguno, designar; ocupante sin
/// suplente disponible, designar un suplente; suplente disponible, ponerlo en funciones.
/// </para>
/// </remarks>
public record CatedraSinDocenteEnFuncionesResponse(
	Guid CatedraID,
	Guid MateriaID,
	Guid CursoID,
	string Grado,
	string NivelEducativo,
	string Materia,
	string Division,
	int CargaHoraria,
	string? Ocupante,
	string? Suplente);
