using Domain.Catedras.Horarios;
using Domain.Cursos;
using Domain.Shared;

namespace EDUSIS.Seed;

/// <summary>
/// Catálogo fijo de la escuela demo: qué cursos y divisiones existen, en qué turno y con qué
/// espacios curriculares. Está escrito a mano y no generado con Bogus a propósito — un plan de
/// estudios inventado al azar produce datos que no se pueden leer para verificar una pantalla,
/// mientras que un plan plausible sí.
/// </summary>
internal static class EscuelaDemo
{
	/// <summary>
	/// Horas cátedra que toma como máximo un mismo docente. Deja lugar para que el reparto de
	/// horarios encuentre huecos entre sus divisiones.
	/// </summary>
	private const int HORAS_POR_DOCENTE = 20;

	private static readonly DivisionDemo[] UNA_DE_MANANA = { new("A", Turno.Mañana) };
	private static readonly DivisionDemo[] UNA_DE_TARDE = { new("A", Turno.Tarde) };
	private static readonly DivisionDemo[] MANANA_Y_TARDE = { new("A", Turno.Mañana), new("B", Turno.Tarde) };

	/// <summary>
	/// Los cursos, del primero de primaria al último de secundaria. <strong>El orden es la
	/// escalera por la que promocionan los alumnos</strong>: quien aprueba un curso cursa el
	/// siguiente al año siguiente.
	/// </summary>
	internal static readonly CursoDemo[] Cursos =
	{
		new(NivelEducativo.Primaria, Grado.Primero, UNA_DE_TARDE),
		new(NivelEducativo.Primaria, Grado.Segundo, UNA_DE_TARDE),
		new(NivelEducativo.Primaria, Grado.Tercero, UNA_DE_TARDE),
		new(NivelEducativo.Primaria, Grado.Cuarto, UNA_DE_TARDE),
		new(NivelEducativo.Primaria, Grado.Quinto, UNA_DE_TARDE),
		new(NivelEducativo.Primaria, Grado.Sexto, UNA_DE_TARDE),
		new(NivelEducativo.Secundaria, Grado.Primero, MANANA_Y_TARDE),
		new(NivelEducativo.Secundaria, Grado.Segundo, MANANA_Y_TARDE),
		new(NivelEducativo.Secundaria, Grado.Tercero, MANANA_Y_TARDE),
		new(NivelEducativo.Secundaria, Grado.Cuarto, UNA_DE_MANANA),
		new(NivelEducativo.Secundaria, Grado.Quinto, UNA_DE_MANANA),
		new(NivelEducativo.Secundaria, Grado.Sexto, UNA_DE_MANANA),
		// Séptimo de escuela técnica, de noche, y con el cargo de preceptor vacante.
		new(NivelEducativo.Secundaria, Grado.Septimo, new[] { new DivisionDemo("A", Turno.Noche, ConPreceptor: false) })
	};

	internal static int IndiceDe(NivelEducativo nivel, Grado grado) =>
		Array.FindIndex(Cursos, curso => curso.Nivel == nivel && curso.Grado == grado);

	/// <summary>
	/// Qué docente dicta cada cátedra, por posición, en el orden curso → división → espacio. Cada
	/// docente se queda en su área hasta completar <see cref="HORAS_POR_DOCENTE"/>.
	/// </summary>
	internal static IReadOnlyList<int> RepartoDeCatedras()
	{
		var reparto = new List<int>();
		var enCursoPorArea = new Dictionary<string, (int Docente, int Horas)>();
		var siguiente = 0;

		foreach (var curso in Cursos)
		{
			for (var i = 0; i < curso.Divisiones.Count; i++)
			{
				foreach (var espacio in PlanDeEstudios(curso.Nivel, curso.Grado))
				{
					if (!enCursoPorArea.TryGetValue(espacio.Area, out var asignado)
						|| asignado.Horas + espacio.HorasCatedra > HORAS_POR_DOCENTE)
					{
						asignado = (siguiente++, 0);
					}

					enCursoPorArea[espacio.Area] = (asignado.Docente, asignado.Horas + espacio.HorasCatedra);
					reparto.Add(asignado.Docente);
				}
			}
		}

		return reparto;
	}

	/// <summary>
	/// Plan de estudios vigente. Suma como mucho 32 horas cátedra, que entran en las 35 de los
	/// turnos tarde y noche y en las 40 del turno mañana.
	/// </summary>
	internal static IReadOnlyList<EspacioCurricular> PlanDeEstudios(NivelEducativo nivel, Grado grado) =>
		nivel == NivelEducativo.Primaria ? PlanDePrimaria(grado) : PlanDeSecundaria(grado);

	/// <summary>
	/// Plan reemplazado por el vigente, sólo en los cursos que cambiaron: es una currícula cerrada
	/// con sus materias.
	/// </summary>
	internal static IReadOnlyList<EspacioCurricular> PlanAnterior(NivelEducativo nivel, Grado grado) =>
		(nivel, grado) switch
		{
			(NivelEducativo.Secundaria, Grado.Primero) => new EspacioCurricular[]
			{
				new("Lengua", 5, LENGUA),
				new("Matemática", 5, MATEMATICA),
				new("Ciencias Naturales", 5, NATURALES),
				new("Ciencias Sociales", 5, SOCIALES),
				new("Plástica", 3, ARTE),
				new("Educación Física", 3, EDUCACION_FISICA)
			},
			(NivelEducativo.Secundaria, Grado.Cuarto) => new EspacioCurricular[]
			{
				new("Literatura", 5, LENGUA),
				new("Matemática", 5, MATEMATICA),
				new("Fisicoquímica", 6, FISICOQUIMICA),
				new("Historia", 4, SOCIALES),
				new("Contabilidad", 4, JURIDICO_CONTABLE),
				new("Educación Física", 3, EDUCACION_FISICA)
			},
			_ => Array.Empty<EspacioCurricular>()
		};

	#region Áreas
	private const string LENGUA = "Lengua";
	private const string MATEMATICA = "Matemática";
	private const string NATURALES = "Ciencias Naturales";
	private const string FISICOQUIMICA = "Fisicoquímica";
	private const string SOCIALES = "Ciencias Sociales";
	private const string INGLES = "Inglés";
	private const string EDUCACION_FISICA = "Educación Física";
	private const string TECNOLOGIA = "Tecnología";
	private const string ARTE = "Arte";
	private const string JURIDICO_CONTABLE = "Jurídico-contable";
	private const string HUMANIDADES = "Humanidades";
	#endregion

	private static IReadOnlyList<EspacioCurricular> PlanDePrimaria(Grado grado)
	{
		// Las cuatro áreas básicas las da el maestro del grado; las especiales, un docente de área.
		var maestro = $"Maestro de grado {grado}";

		return new EspacioCurricular[]
		{
			new("Lengua", 6, maestro),
			new("Matemática", 6, maestro),
			new("Ciencias Naturales", 4, maestro),
			new("Ciencias Sociales", 4, maestro),
			new("Educación Física", 3, EDUCACION_FISICA),
			new("Inglés", 2, INGLES),
			new("Educación Artística", 2, ARTE)
		};
	}

	private static IReadOnlyList<EspacioCurricular> PlanDeSecundaria(Grado grado) =>
		grado switch
		{
			Grado.Primero => new EspacioCurricular[]
			{
				new("Lengua y Literatura", 5, LENGUA),
				new("Matemática", 5, MATEMATICA),
				new("Ciencias Naturales", 4, NATURALES),
				new("Ciencias Sociales", 4, SOCIALES),
				new("Inglés", 3, INGLES),
				new("Educación Física", 3, EDUCACION_FISICA),
				new("Educación Tecnológica", 4, TECNOLOGIA),
				new("Educación Artística", 4, ARTE)
			},
			Grado.Segundo => new EspacioCurricular[]
			{
				new("Lengua y Literatura", 5, LENGUA),
				new("Matemática", 5, MATEMATICA),
				new("Biología", 4, NATURALES),
				new("Historia", 4, SOCIALES),
				new("Geografía", 3, SOCIALES),
				new("Inglés", 3, INGLES),
				new("Educación Física", 3, EDUCACION_FISICA),
				new("Educación Tecnológica", 5, TECNOLOGIA)
			},
			Grado.Tercero => new EspacioCurricular[]
			{
				new("Lengua y Literatura", 5, LENGUA),
				new("Matemática", 5, MATEMATICA),
				new("Física", 4, FISICOQUIMICA),
				new("Química", 4, FISICOQUIMICA),
				new("Historia", 4, SOCIALES),
				new("Geografía", 3, SOCIALES),
				new("Inglés", 3, INGLES),
				new("Educación Física", 4, EDUCACION_FISICA)
			},
			Grado.Cuarto => new EspacioCurricular[]
			{
				new("Literatura", 4, LENGUA),
				new("Matemática", 5, MATEMATICA),
				new("Física", 4, FISICOQUIMICA),
				new("Química", 4, FISICOQUIMICA),
				new("Historia", 4, SOCIALES),
				new("Economía", 4, JURIDICO_CONTABLE),
				new("Inglés", 4, INGLES),
				new("Educación Física", 3, EDUCACION_FISICA)
			},
			Grado.Quinto => new EspacioCurricular[]
			{
				new("Literatura", 4, LENGUA),
				new("Análisis Matemático", 5, MATEMATICA),
				new("Física", 4, FISICOQUIMICA),
				new("Historia Argentina", 4, SOCIALES),
				new("Geografía Argentina", 4, SOCIALES),
				new("Derecho", 4, JURIDICO_CONTABLE),
				new("Inglés", 4, INGLES),
				new("Educación Física", 3, EDUCACION_FISICA)
			},
			Grado.Sexto => new EspacioCurricular[]
			{
				new("Literatura Argentina", 4, LENGUA),
				new("Matemática Aplicada", 5, MATEMATICA),
				new("Filosofía", 4, HUMANIDADES),
				new("Economía Política", 4, JURIDICO_CONTABLE),
				new("Proyecto de Investigación", 5, HUMANIDADES),
				new("Ciudadanía y Trabajo", 3, JURIDICO_CONTABLE),
				new("Inglés Técnico", 4, INGLES),
				new("Educación Física", 3, EDUCACION_FISICA)
			},
			Grado.Septimo => new EspacioCurricular[]
			{
				new("Prácticas Profesionalizantes", 8, TECNOLOGIA),
				new("Gestión de Proyectos", 4, HUMANIDADES),
				new("Matemática Financiera", 4, MATEMATICA),
				new("Inglés Técnico", 3, INGLES),
				new("Marco Jurídico", 4, JURIDICO_CONTABLE),
				new("Emprendimientos Productivos", 4, JURIDICO_CONTABLE)
			},
			_ => Array.Empty<EspacioCurricular>()
		};

	/// <summary>Un curso con sus divisiones, en orden alfabético.</summary>
	internal sealed record CursoDemo(NivelEducativo Nivel, Grado Grado, IReadOnlyList<DivisionDemo> Divisiones)
	{
		internal int EdadEsperada => EdadEscolar.EdadEsperada(Nivel, Grado);
	}

	/// <summary>Una división del curso. Es una letra porque <c>Division</c> exige una sola.</summary>
	internal sealed record DivisionDemo(string Letra, Turno Turno, bool ConPreceptor = true);

	/// <summary>Un espacio curricular: cómo se llama, cuántas horas cátedra tiene y qué área lo dicta.</summary>
	internal readonly record struct EspacioCurricular(string Descripcion, int HorasCatedra, string Area);
}
