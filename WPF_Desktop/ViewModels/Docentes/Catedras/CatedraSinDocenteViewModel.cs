using Core.ServicioCatedras.DTOs.Responses;
using System;
using WPF_Desktop.Store;

namespace WPF_Desktop.ViewModels.Docentes.Catedras;

/// <summary>
/// Fila de una cátedra sin docente en funciones: dónde está, quién la ocupa y qué falta para
/// cubrirla. La comparten el listado de Docentes y el aviso que deja la aprobación de una licencia.
/// </summary>
internal sealed class CatedraSinDocenteViewModel
{
	private readonly CatedraSinDocenteEnFuncionesResponse _catedra;

	public CatedraSinDocenteViewModel(CatedraSinDocenteEnFuncionesResponse catedra)
	{
		_catedra = catedra ?? throw new ArgumentNullException(nameof(catedra), "No se puede mostrar una cátedra sin sus datos.");
	}

	public Guid CatedraID => _catedra.CatedraID;
	public string Materia => _catedra.Materia;
	public string Division => _catedra.Division;
	public int CargaHoraria => _catedra.CargaHoraria;
	public string Ocupante => _catedra.Ocupante ?? "Sin designar";
	public string Suplente => _catedra.Suplente ?? "Sin suplente";
	public bool TieneSuplente => _catedra.Suplente is not null;

	/// <summary>
	/// El paso que falta, deducido de las designaciones vigentes que trae <c>Core</c>
	/// (<c>Catedra.OcupanteVigente</c> y <c>Catedra.SuplenteVigenteDe</c>).
	/// </summary>
	public string QueFalta =>
		_catedra.Ocupante is null
			? "Designar un docente"
			: _catedra.Suplente is null
				? "Designar un suplente"
				: "Poner en funciones al suplente";

	/// <summary>
	/// Deja elegida la cátedra en los tres stores que lee Situación de revista y las pantallas a las
	/// que se vuelve desde ella: cátedra, materia y curso.
	/// </summary>
	/// <remarks>
	/// Sin el curso, la miga "Diseño curricular" de Cátedras abriría con el curso de otra pantalla
	/// (o con ninguno): <c>GestionCurriculasViewModel</c> lo lee de <see cref="CursoStore"/>.
	/// </remarks>
	public void Elegir(CursoStore cursoStore, MateriaStore materiaStore, CatedraStore catedraStore)
	{
		cursoStore.Curso = new CursoSeleccionado(_catedra.CursoID, _catedra.Grado, _catedra.NivelEducativo);
		materiaStore.Materia = new MateriaSeleccionada(_catedra.CursoID, _catedra.MateriaID, _catedra.Materia);
		catedraStore.Catedra = _catedra.CatedraID;
	}

	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{Materia}, {Division}";
}
