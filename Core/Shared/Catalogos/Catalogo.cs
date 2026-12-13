using Core.Shared.Documentos;
using Domain.Catedras.Horarios;
using Domain.Catedras.SituacionesRevista;
using Domain.Cursantes.Calificaciones;
using Domain.Cursos;
using Domain.Docentes.Puestos;
using Domain.Personas;
using Domain.Personas.Domicilios;
using Domain.Shared;

namespace Core.Shared.Catalogos;

/// <summary>
/// Valores admitidos de los enumerados del dominio, como el texto que viaja en los DTOs, para que
/// la presentación arme sus selectores sin referenciar <c>Domain</c>.
/// </summary>
/// <remarks>
/// Cada lista sale del enumerado con <see cref="Enum.GetNames{TEnum}"/>: no es una copia que haya
/// que mantener a mano. Un valor nuevo en el dominio aparece acá sin tocar nada.
/// </remarks>
public static class Catalogo
{
	public static IReadOnlyList<string> Sexos { get; } = Nombres<Sexo>();
	public static IReadOnlyList<string> Viviendas { get; } = Nombres<Vivienda>();
	public static IReadOnlyList<string> Posiciones { get; } = Nombres<Posicion>();
	public static IReadOnlyList<string> NivelesEducativos { get; } = Nombres<NivelEducativo>();
	public static IReadOnlyList<string> Grados { get; } = Nombres<Grado>();
	public static IReadOnlyList<string> Periodos { get; } = Nombres<Periodo>();
	public static IReadOnlyList<string> Cargos { get; } = Nombres<Cargo>();
	public static IReadOnlyList<string> Turnos { get; } = Nombres<Turno>();

	/// <summary>
	/// Días en que se dictan clases: lunes a viernes. El enumerado admite sábado y domingo, pero el
	/// horario de una cátedra se arma sólo con estos.
	/// </summary>
	public static IReadOnlyList<string> DiasDeClase { get; } = new[]
	{
		Dia.Lunes, Dia.Martes, Dia.Miercoles, Dia.Jueves, Dia.Viernes
	}.Select(x => x.ToString()).ToList();

	/// <summary>"1° Año" a partir del nombre del grado. Cadena vacía si el nombre no es un grado.</summary>
	/// <remarks>Misma lectura del <c>DescriptionAttribute</c> que usan los documentos.</remarks>
	public static string DescribirGrado(string? grado) =>
		Describir<Grado>(grado);

	/// <summary>"1° cuatrimestre" a partir del nombre del período. Cadena vacía si el nombre no es un período.</summary>
	public static string DescribirPeriodo(string? periodo) =>
		Describir<Periodo>(periodo);

	private static IReadOnlyList<string> Nombres<TEnum>()
		where TEnum : struct, Enum =>
		Enum.GetNames<TEnum>();

	// Un nombre que no es miembro da un hueco en pantalla, no una excepción: se llama al dibujar.
	private static string Describir<TEnum>(string? nombre)
		where TEnum : struct, Enum =>
		!string.IsNullOrWhiteSpace(nombre) && Enum.TryParse<TEnum>(nombre, out var valor) && Enum.IsDefined(valor)
			? ContextoAcademico.Describir(valor)
			: string.Empty;
}

/// <summary>Períodos de calificación del ciclo lectivo, con el nombre que viaja en los DTOs.</summary>
public static class PeriodosDeCalificacion
{
	public const string PrimerCuatrimestre = nameof(Periodo.PrimerCuatrimestre);
	public const string SegundoCuatrimestre = nameof(Periodo.SegundoCuatrimestre);
	public const string Final = nameof(Periodo.Final);
}

/// <summary>Estados de un puesto docente, con el nombre que viaja en los DTOs.</summary>
public static class EstadosDePuesto
{
	public const string Activo = nameof(EstadoPuesto.Activo);
	public const string Pendiente = nameof(EstadoPuesto.Pendiente);
	public const string Inactivo = nameof(EstadoPuesto.Inactivo);

	/// <summary>Estados con los que se da de alta un puesto: el que todavía no empezó y el que ya se ejerce.</summary>
	public static IReadOnlyList<string> DeAlta { get; } = new[] { Pendiente, Activo };
}
