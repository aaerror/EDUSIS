using WPF_Desktop.Shared;
using CommunityToolkit.Mvvm.ComponentModel;
using Core.ServicioCursos.DTOs.Responses;
using System;

namespace WPF_Desktop.ViewModels.Cursos;

internal partial class CursoViewModel : ObservableObject
{
	#region Response
	private readonly CursoResponse? _cursoResponse;
	#endregion

	[ObservableProperty]
	private Guid _cursoID = Guid.Empty;

	[ObservableProperty]
	private string _grado = string.Empty;

	[ObservableProperty]
	private string _nivelEducativo = string.Empty;

	//TODO: Recuperar contadores de divisiones (Divisiones) y alumnos (Alumnos) como feature

	public CursoViewModel(CursoResponse cursoResponses)
	{
		if (cursoResponses is not null)
		{
			_cursoResponse = cursoResponses;

			// Grado y nivel son el NOMBRE del miembro del enum: el texto legible lo da Grados.Decir,
			// y la comparación de edad (EncuadresEtarios) los recibe así.
			CursoID = _cursoResponse.CursoID;
			Grado = _cursoResponse.Grado;
			NivelEducativo = _cursoResponse.NivelEducativo;
		}
	}

	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		Grados.DecirCurso(Grado, NivelEducativo);
}