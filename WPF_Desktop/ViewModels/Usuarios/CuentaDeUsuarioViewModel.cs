using Core.ServicioAutenticaciones.DTOs.Responses;
using System;
using System.Collections.Generic;

namespace WPF_Desktop.ViewModels.Usuarios;

/// <summary>
/// Una fila del listado de cuentas. Envuelve el <see cref="UsuarioResponse"/> en lugar de
/// enlazarlo directo: el ToString de un record expone sus Guid, y es lo que UI Automation leía
/// como nombre de cada fila.
/// </summary>
internal sealed class CuentaDeUsuarioViewModel
{
	public CuentaDeUsuarioViewModel(UsuarioResponse cuenta)
	{
		if (cuenta is null)
		{
			throw new ArgumentNullException(nameof(cuenta), "No se puede mostrar la cuenta sin los datos que devuelve Core.");
		}

		UsuarioID = cuenta.UsuarioID;
		DocenteID = cuenta.DocenteID;
		Usuario = cuenta.Usuario;
		NombreCompleto = cuenta.NombreCompleto;
		Puesto = cuenta.Puesto;
		RolesIDs = cuenta.RolesIDs;
	}

	public Guid UsuarioID { get; }
	public Guid DocenteID { get; }
	public string Usuario { get; }
	public string NombreCompleto { get; }
	public string Puesto { get; }
	public IReadOnlyList<int> RolesIDs { get; }

	public override string ToString() => $"{NombreCompleto} ({Usuario})";
}
