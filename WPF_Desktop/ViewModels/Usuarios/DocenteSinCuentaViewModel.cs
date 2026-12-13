using Core.ServicioDocentes.DTOs.Responses;
using System;

namespace WPF_Desktop.ViewModels.Usuarios;

/// <summary>
/// Una fila del listado de docentes sin cuenta. Envuelve el <see cref="LegajoDocenteResponse"/>
/// por lo mismo que <see cref="CuentaDeUsuarioViewModel"/>: el ToString del record exponía sus Guid
/// como nombre accesible de la fila.
/// </summary>
internal sealed class DocenteSinCuentaViewModel
{
	public DocenteSinCuentaViewModel(LegajoDocenteResponse docente)
	{
		if (docente is null)
		{
			throw new ArgumentNullException(nameof(docente), "No se puede mostrar el docente sin los datos que devuelve Core.");
		}

		DocenteID = docente.DocenteID;
		Legajo = docente.Legajo;
		NombreCompleto = docente.NombreCompleto;
		DNI = docente.DNI;
	}

	public Guid DocenteID { get; }
	public string Legajo { get; }
	public string NombreCompleto { get; }
	public string DNI { get; }

	public override string ToString() => $"{NombreCompleto}, legajo {Legajo}";
}
