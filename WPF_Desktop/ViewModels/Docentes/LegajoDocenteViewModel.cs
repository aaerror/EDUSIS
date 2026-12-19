using CommunityToolkit.Mvvm.ComponentModel;
using Core.ServicioDocentes.DTOs.Responses;
using Core.Shared.Catalogos;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System;

namespace WPF_Desktop.ViewModels.Docentes;

internal partial class LegajoDocenteViewModel : ObservableValidator
{
	[ObservableProperty]
	private Guid _docenteID = Guid.Empty;

	[ObservableProperty]
	private string _nombreCompleto = string.Empty;

	/*
		NINGUNO DE ESTOS CAMPOS SE VALIDABA. Legajo declaraba sus reglas pero le faltaba
		[NotifyDataErrorInfo], que es lo que hace que el setter generado llame a
		ValidateProperty: sin ese atributo los otros dos son decoración y HasErrors nunca
		pasa a true. Era el único ViewModel de formulario del alta sin el par completo, y la
		vista ya pedía ValidatesOnNotifyDataErrors sobre los tres campos. Con lo cual un
		legajo "abc" llegaba entero hasta Domain.Docentes.Docente.ValidarLegajo y volvía como
		"Verificar el legajo del docente: legajoDocente." —el nombre del parámetro, después de
		recorrer los dos pasos—.

		[Range(6,6)] estaba MAL y por eso convenía que no corriera: Range sobre un string
		convierte el texto a int y lo compara contra el intervalo, así que el legajo válido
		123456 daba fuera de rango. Lo que el autor quería decir —seis dígitos— ya lo dice la
		expresión regular, que es la misma que usa el dominio.

		El prefijo y el posfijo validan la FORMA, no qué prefijos existen: cuáles son legales
		lo decide Domain.Docentes.Docente.ValidarCuil y no se copia acá.
	*/
	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe ingresar el legajo.")]
	[RegularExpression(@"^(\d{6})$", ErrorMessage = "El legajo es un número de seis dígitos.")]
	[NotifyDataErrorInfo]
	[ObservableProperty]
	private string _legajo = string.Empty;

	// El cuerpo del CUIL es el DNI a ocho dígitos: un DNI de siete (anterior a 10.000.000) lleva un
	// cero a la izquierda. Sin el relleno, el CUIL salía de diez dígitos y el dominio lo rechazaba.
	public string CodigoUnicoIdentificacionLaboral => $"{PrefijoCuil}{DocumentoNacionalIdentidad?.PadLeft(8, '0')}{PosfijoCuil}";

	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe ingresar el prefijo del CUIL.")]
	[RegularExpression(@"^(\d{2})$", ErrorMessage = "El prefijo del CUIL son dos dígitos.")]
	[NotifyDataErrorInfo]
	[NotifyPropertyChangedFor(nameof(CodigoUnicoIdentificacionLaboral))]
	[ObservableProperty]
	private string _prefijoCuil = string.Empty;

	[NotifyPropertyChangedFor(nameof(CodigoUnicoIdentificacionLaboral))]
	[ObservableProperty]
	private string _documentoNacionalIdentidad = string.Empty;

	[Required(AllowEmptyStrings = false, ErrorMessage = "Se debe ingresar el verificador del CUIL.")]
	[RegularExpression(@"^(\d{1})$", ErrorMessage = "El verificador del CUIL es un dígito.")]
	[NotifyDataErrorInfo]
	[NotifyPropertyChangedFor(nameof(CodigoUnicoIdentificacionLaboral))]
	[ObservableProperty]
	private string _posfijoCuil = string.Empty;

	[ObservableProperty]
	private DateTime _fechaAlta = DateTime.Now.Date;

	[ObservableProperty]
	private DateTime? _fechaBaja = null;

	[ObservableProperty]
	private bool _estaActivo = true;

	#region Índice
	/// <summary>Puestos en ejercicio o pendientes; sólo los trae el listado del índice.</summary>
	public IReadOnlyCollection<PuestoEnIndiceResponse> Puestos { get; } = Array.Empty<PuestoEnIndiceResponse>();

	public bool EnLicencia { get; }

	public bool TienePuestoPendiente => Puestos.Any(x => x.Estado == EstadosDePuesto.Pendiente);

	/// <summary>Las posiciones que ejerce o espera ejercer, sin repetir: "Profesor, Preceptor".</summary>
	public string Posiciones => string.Join(", ", Puestos.Select(x => x.Posicion).Distinct());
	#endregion

	public LegajoDocenteViewModel(LegajoDocenteResponse? legajoDocenteResponse)
	{
		if (legajoDocenteResponse is not null)
		{
			string cuil = legajoDocenteResponse.CUIL;

			DocenteID = legajoDocenteResponse.DocenteID;
			NombreCompleto = legajoDocenteResponse.NombreCompleto;
			Legajo = legajoDocenteResponse.Legajo;
			PrefijoCuil = cuil.Remove(2);
			DocumentoNacionalIdentidad = legajoDocenteResponse.DNI;
			PosfijoCuil = cuil[cuil.Length - 1].ToString();
			FechaAlta = legajoDocenteResponse.FechaInicio;
			FechaBaja = legajoDocenteResponse.FechaFin;
			EstaActivo = legajoDocenteResponse.Activo;
			Puestos = legajoDocenteResponse.Puestos ?? Array.Empty<PuestoEnIndiceResponse>();
			EnLicencia = legajoDocenteResponse.EnLicencia;
		}
	}

	/// <inheritdoc cref="WPF_Desktop.ViewModels.Shared.InformacionPersonalViewModel.Validar"/>
	public void Validar() =>
		ValidateAllProperties();

	/// <summary>Nombre accesible de la fila: UI Automation lee el ToString del elemento enlazado.</summary>
	public override string ToString() =>
		$"{NombreCompleto}, legajo {Legajo}";
}
