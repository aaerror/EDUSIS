using Domain.Docentes.Puestos;
using System.ComponentModel.DataAnnotations;
using System;

namespace WPF_Desktop.Validations;

/// <summary>
/// Fecha de inicio de un puesto, condicionada por su estado de alta: un puesto <c>Pendiente</c> no
/// puede empezar antes de hoy, y uno <c>Activo</c> registra un cargo que ya se ejerce, así que no
/// puede empezar después. Es el espejo de las reglas de <c>Puesto</c>, para que el formulario las
/// marque en el campo en lugar de esperar al diálogo de error.
/// </summary>
internal class FechaInicioSegunEstado : ValidationAttribute
{
	public string PropiedadEstado { get; }


	public FechaInicioSegunEstado(string propiedadEstado)
	{
		PropiedadEstado = propiedadEstado;
	}

	protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
	{
		if (value is not DateTime fecha)
		{
			return ValidationResult.Success;
		}

		var instancia = validationContext.ObjectInstance;
		var estado = instancia?.GetType().GetProperty(PropiedadEstado)?.GetValue(instancia) as string;

		if (estado == nameof(EstadoPuesto.Activo) && fecha.Date > DateTime.Today)
		{
			return new ValidationResult("Un puesto activo ya está en ejercicio: su inicio no puede ser posterior a hoy.");
		}

		if (estado != nameof(EstadoPuesto.Activo) && fecha.Date < DateTime.Today)
		{
			return new ValidationResult("Un puesto pendiente no puede comenzar antes de hoy. Si el docente ya ejerce el cargo, el estado debe ser Activo.");
		}

		return ValidationResult.Success;
	}
}
