using Domain.Alumnos;
using Domain.Asistencias;
using Domain.Cursantes;
using Domain.Cursantes.Calificaciones;
using Domain.Cursos;
using Domain.Materias;
using Domain.Personas;
using Domain.Shared;
using EDUSIS.TestSupport.Builders;
using Microsoft.Extensions.Logging;

namespace EDUSIS.Seed;

/// <summary>
/// Alumnado: quién es cada alumno, por qué cursos pasó, qué notas sacó y cuánto asistió.
/// </summary>
/// <remarks>
/// La trayectoria se arma hacia atrás desde el curso actual, y las notas de cada ciclo salen de
/// ella: quien repite desaprobó materias ese año y quien promociona, a lo sumo, adeuda dos. Sortear
/// las notas por separado daría historias imposibles, que es lo primero que se nota en un perfil.
/// </remarks>
internal sealed partial class Sembradora
{
	#region Parámetros del alumnado
	/// <summary>Alumnos por división en el ciclo actual. Lejos de <c>Division.MAX_ALUMNOS</c>: alcanza para ver una lista.</summary>
	private const int ALUMNOS_POR_DIVISION = 8;

	/// <summary>Ciclos lectivos terminados que se siembran además del actual.</summary>
	private const int CICLOS_ANTERIORES = 2;

	/// <summary>Uno de cada tantos alumnos repite el curso que hizo el año anterior.</summary>
	private const int ALUMNOS_POR_RECURSANTE = 10;

	/// <summary>Uno de cada tantos viene de otra escuela y no tiene ciclos anteriores en ésta.</summary>
	private const int ALUMNOS_POR_INGRESANTE = 15;

	private const int EGRESADOS_POR_CICLO = 4;

	/// <summary>Días hábiles recientes con planilla de asistencia tomada.</summary>
	private const int DIAS_DE_ASISTENCIA = 5;
	#endregion

	#region Calendario
	/// <summary>
	/// Ciclo en curso. En enero y febrero todavía es el del año anterior: el nuevo empieza en marzo
	/// y sus inscripciones tendrían fecha futura.
	/// </summary>
	private static readonly int CICLO_ACTUAL = DateTime.Today.Month >= 3
		? DateTime.Today.Year
		: DateTime.Today.Year - 1;

	private static readonly int PRIMER_CICLO = CICLO_ACTUAL - CICLOS_ANTERIORES;

	private static DateTime InicioDeClases(int ciclo) => new(ciclo, 3, 1);

	private static DateTime FinDeClases(int ciclo) => new(ciclo, 12, 18);

	/// <summary>El mismo día, o el lunes siguiente si cae en fin de semana.</summary>
	private static DateTime DiaHabil(DateTime fecha) =>
		fecha.DayOfWeek switch
		{
			DayOfWeek.Saturday => fecha.AddDays(2),
			DayOfWeek.Sunday => fecha.AddDays(1),
			_ => fecha
		};
	#endregion

	#region Trayectorias
	private async Task<AlumnadoSembrado> SembrarAlumnadoAsync(List<CursoSembrado> cursos)
	{
		var alumnos = new List<Alumno>();
		var cursantes = new List<Cursante>();

		for (var i = 0; i < cursos.Count; i++)
		{
			foreach (var division in cursos[i].Divisiones)
			{
				for (var k = 0; k < ALUMNOS_POR_DIVISION; k++)
				{
					Incorporar(TrayectoriaHasta(i, division.Definicion.Letra, alumnos.Count), salida: null);
				}
			}
		}

		IncorporarEgresados();
		IncorporarCasosParticulares();

		// Sin inscribir, para probar la inscripción a mano: el encuadre etario se advierte recién ahí.
		alumnos.AddRange(EdadesSinInscribir().Select(edad => NuevoAlumno(edad, DateTime.Today)));

		await GuardarEnLotesAsync(_unidadDeTrabajo.Alumnos, alumnos);
		await GuardarEnLotesAsync(_unidadDeTrabajo.Cursantes, cursantes);

		_logger.LogInformation(
			"Alumnos sembrados: {Alumnos}, con {Inscripciones} inscripciones en {Ciclos} ciclos y {Calificaciones} calificaciones.",
			alumnos.Count,
			cursantes.Count,
			CICLOS_ANTERIORES + 1,
			cursantes.Sum(cursante => cursante.Calificaciones.Count));

		return new AlumnadoSembrado(alumnos, cursantes);

		void Incorporar(IReadOnlyList<Cursada> trayectoria, Salida? salida)
		{
			var ultima = trayectoria[^1];
			var edad = EscuelaDemo.Cursos[ultima.Curso].EdadEsperada
				+ (DateTime.Today.Year - ultima.Ciclo)
				+ _faker.Random.Int(0, 1)
				+ (ultima.EsRecursante ? 1 : 0);

			var alumno = NuevoAlumno(edad, InicioDeClases(trayectoria[0].Ciclo));
			alumnos.Add(alumno);

			foreach (var cursada in trayectoria)
			{
				var curso = cursos[cursada.Curso];
				var division = curso.Divisiones.First(x => x.Definicion.Letra == cursada.Letra);
				var cursante = NuevoCursante(division, alumno, cursada, InicioDeClases(cursada.Ciclo));
				cursantes.Add(cursante);

				// El abandono cierra la inscripción y corta las notas en esa fecha; el egreso no,
				// porque la inscripción del último ciclo quedó completa.
				var abandono = salida is { Egresa: false } && cursada == ultima ? salida.Fecha : (DateTime?) null;
				Calificar(curso.Materias, cursada, fecha => abandono is null || fecha < abandono ? cursante : null);

				if (abandono is not null)
				{
					cursante.DarDeBaja(abandono.Value);
				}
			}

			if (salida is not null)
			{
				using var _ = Reloj.Fijar(new RelojFijo(salida.Fecha));
				alumno.Desinscribir();
			}
		}

		// Sin materias pendientes y dados de baja al cerrar su último año.
		void IncorporarEgresados()
		{
			var ultimoCurso = cursos.Count - 1;

			for (var egreso = PRIMER_CICLO; egreso < CICLO_ACTUAL; egreso++)
			{
				for (var k = 0; k < EGRESADOS_POR_CICLO; k++)
				{
					var trayectoria = new List<Cursada>();

					for (var ciclo = PRIMER_CICLO; ciclo <= egreso; ciclo++)
					{
						trayectoria.Add(new Cursada(ciclo, ultimoCurso - (egreso - ciclo), "A", EsRecursante: false, Pendientes: 0));
					}

					Incorporar(trayectoria, new Salida(FinDeClases(egreso), Egresa: true));
				}
			}
		}

		void IncorporarCasosParticulares()
		{
			var primero = EscuelaDemo.IndiceDe(NivelEducativo.Secundaria, Grado.Primero);

			// Abandonó a mitad del ciclo anterior.
			Incorporar(
				new[]
				{
					new Cursada(CICLO_ACTUAL - 2, primero + 1, "A", EsRecursante: false, Pendientes: 2),
					new Cursada(CICLO_ACTUAL - 1, primero + 2, "A", EsRecursante: false, Pendientes: 4)
				},
				new Salida(new DateTime(CICLO_ACTUAL - 1, 8, 14), Egresa: false));

			// Pase a otra escuela durante el ciclo actual, si la fecha ya pasó.
			var pase = new DateTime(CICLO_ACTUAL, 8, 21);
			if (pase <= DateTime.Today)
			{
				Incorporar(
					new[] { new Cursada(CICLO_ACTUAL, primero, "B", EsRecursante: false, Pendientes: 0) },
					new Salida(pase, Egresa: false));
			}

			// Traslado de la división A a la B: dos inscripciones del mismo ciclo, con las notas
			// repartidas entre las dos. El boletín las tiene que unir.
			var traslado = new DateTime(CICLO_ACTUAL, 8, 24);
			if (traslado <= DateTime.Today)
			{
				var cursada = new Cursada(CICLO_ACTUAL, primero, "A", EsRecursante: false, Pendientes: 0);
				var curso = cursos[primero];
				var alumno = NuevoAlumno(EscuelaDemo.Cursos[primero].EdadEsperada, InicioDeClases(CICLO_ACTUAL));
				var origen = NuevoCursante(curso.Divisiones[0], alumno, cursada, InicioDeClases(CICLO_ACTUAL));
				var destino = NuevoCursante(curso.Divisiones[1], alumno, cursada, traslado);

				Calificar(curso.Materias, cursada, fecha => fecha < traslado ? origen : destino);
				origen.DarDeBaja(traslado);

				alumnos.Add(alumno);
				cursantes.Add(origen);
				cursantes.Add(destino);
			}
		}
	}

	/// <summary>
	/// Los ciclos de un alumno que hoy está en <paramref name="cursoActual"/>, del más viejo al actual.
	/// </summary>
	private List<Cursada> TrayectoriaHasta(int cursoActual, string letra, int indiceDeAlumno)
	{
		// En el ciclo actual nadie promocionó todavía: cualquiera puede estar debiendo materias.
		var pendientes = _faker.Random.Int(1, 10) switch
		{
			1 => 3,
			2 or 3 => 1,
			_ => 0
		};

		var recursa = indiceDeAlumno % ALUMNOS_POR_RECURSANTE == ALUMNOS_POR_RECURSANTE - 1;
		var trayectoria = new List<Cursada> { new(CICLO_ACTUAL, cursoActual, letra, recursa, pendientes) };

		if (indiceDeAlumno % ALUMNOS_POR_INGRESANTE == ALUMNOS_POR_INGRESANTE - 2)
		{
			return trayectoria;
		}

		for (var ciclo = CICLO_ACTUAL - 1; ciclo >= PRIMER_CICLO; ciclo--)
		{
			var siguiente = trayectoria[0];
			var curso = siguiente.EsRecursante ? siguiente.Curso : siguiente.Curso - 1;

			if (curso < 0)
			{
				break;
			}

			// El recursante debió materias de más; los demás promocionaron con dos a lo sumo.
			var adeuda = siguiente.EsRecursante
				? _faker.Random.Int(3, 4)
				: _faker.Random.Int(1, 5) == 1 ? _faker.Random.Int(1, 2) : 0;

			trayectoria.Insert(0, new Cursada(ciclo, curso, LetraEn(curso, siguiente, indiceDeAlumno), EsRecursante: false, adeuda));
		}

		return trayectoria;
	}

	/// <summary>
	/// La letra que el alumno tuvo en <paramref name="curso"/>: la misma que después, salvo que el
	/// curso tuviera otras divisiones. Cuando dos se unificaron al pasar de año, alterna entre ellas.
	/// </summary>
	private static string LetraEn(int curso, Cursada siguiente, int indiceDeAlumno)
	{
		var divisiones = EscuelaDemo.Cursos[curso].Divisiones;
		var seUnificaron = divisiones.Count > EscuelaDemo.Cursos[siguiente.Curso].Divisiones.Count;

		return !seUnificaron && divisiones.Any(x => x.Letra == siguiente.Letra)
			? siguiente.Letra
			: divisiones[indiceDeAlumno % divisiones.Count].Letra;
	}

	/// <summary>
	/// Alta en la fecha en que el alumno entró a la escuela. <c>Alumno</c> toma el inicio de su
	/// período de <see cref="Reloj"/>, así que se lo fija mientras se construye.
	/// </summary>
	private Alumno NuevoAlumno(int edad, DateTime fechaAlta)
	{
		using var _ = Reloj.Fijar(new RelojFijo(fechaAlta));

		return new AlumnoBuilder()
			.ConDatosPersonales(DatosPersonalesDe(_faker.PickRandom<Sexo>(), FechaDeNacimientoPara(edad)))
			.ConDomicilio(DomicilioAlAzar())
			.ConEmail(EmailAlAzar())
			.ConTelefono(TelefonoAlAzar())
			.ConLegajo(SiguienteLegajoAlumno())
			.Build();
	}

	private static Cursante NuevoCursante(DivisionSembrada division, Alumno alumno, Cursada cursada, DateTime inicio) =>
		new CursanteBuilder()
			.ConDivision(division.Division.Id)
			.ConAlumno(alumno.Id)
			.ConCicloLectivo(CicloLectivo.Crear(cursada.Ciclo.ToString()))
			.ConFechaInicio(inicio)
			.ComoRecursante(cursada.EsRecursante)
			.Build();

	/// <summary>
	/// Encuadrado en 1° de secundaria, con sobreedad para 1° y por debajo de la edad esperada para
	/// 6°, en ese orden.
	/// </summary>
	private static IEnumerable<int> EdadesSinInscribir()
	{
		var edadDePrimero = EdadEscolar.EdadEsperada(NivelEducativo.Secundaria, Grado.Primero);
		var edadDeSexto = EdadEscolar.EdadEsperada(NivelEducativo.Secundaria, Grado.Sexto);

		yield return edadDePrimero;
		yield return edadDePrimero + EdadEscolar.SOBREEDAD_TOLERADA + 1;
		yield return edadDeSexto - EdadEscolar.ANIOS_DE_VARIANZA_POR_MES_DE_NACIMIENTO - 1;
	}
	#endregion

	#region Calificaciones
	/// <summary>
	/// Las calificaciones de un ciclo en todas las materias del curso, siguiendo el calendario:
	/// cuatrimestres con su recuperatorio, nota final y, si no alcanzó, recuperaciones de diciembre
	/// y febrero.
	/// </summary>
	/// <param name="inscripcionEn">
	/// Inscripción que recibe una nota de esa fecha, o <c>null</c> si el alumno ya no cursaba. Las
	/// fechas futuras se omiten solas: el ciclo actual queda cargado hasta donde llegó el año.
	/// </param>
	private void Calificar(IReadOnlyList<Materia> materias, Cursada cursada, Func<DateTime, Cursante?> inscripcionEn)
	{
		var ciclo = cursada.Ciclo;
		var rendimiento = _faker.Random.Int(6, 9);
		var adeudadas = _faker.Random.Shuffle(materias).Take(cursada.Pendientes).Select(x => x.Id).ToHashSet();

		for (var i = 0; i < materias.Count; i++)
		{
			CalificarMateria(materias[i].Id, adeuda: adeudadas.Contains(materias[i].Id), corrimiento: i);
		}

		// El corrimiento reparte los exámenes de las materias en días distintos.
		void CalificarMateria(Guid materiaID, bool adeuda, int corrimiento)
		{
			var primero = Cuatrimestre(Periodo.PrimerCuatrimestre, new DateTime(ciclo, 6, 29), new DateTime(ciclo, 8, 5));
			var segundo = Cuatrimestre(Periodo.SegundoCuatrimestre, new DateTime(ciclo, 11, 2), new DateTime(ciclo, 11, 16));

			// La nota final la carga el docente y suele ser el promedio de los cuatrimestres.
			var final = Math.Round((primero + segundo) / 2d, 2);
			Registrar(Periodo.Final, new DateTime(ciclo, 11, 30), final, "Promedio de los dos cuatrimestres.");

			if (final >= Calificacion.NOTA_APROBACION)
			{
				return;
			}

			var diciembre = new DateTime(ciclo, 12, 9);
			var apruebaEnDiciembre = !adeuda && _faker.Random.Int(1, 3) > 1;

			if (adeuda && _faker.Random.Int(1, 4) == 1)
			{
				RegistrarAusencia(Periodo.PrimeraRecuperacion, diciembre);
			}
			else
			{
				Registrar(Periodo.PrimeraRecuperacion, diciembre, apruebaEnDiciembre ? NotaAprobada() : NotaDesaprobada());
			}

			if (!apruebaEnDiciembre)
			{
				Registrar(Periodo.SegundaRecuperacion, new DateTime(ciclo + 1, 2, 15), adeuda ? NotaDesaprobada() : NotaAprobada());
			}

			// Devuelve la nota que quedó del período: la del recuperatorio cuando lo hubo.
			int Cuatrimestre(Periodo periodo, DateTime fecha, DateTime fechaRecuperatorio)
			{
				if (_faker.Random.Int(1, 40) == 1)
				{
					RegistrarAusencia(periodo, fecha);
				}
				else
				{
					var nota = adeuda ? NotaDesaprobada() : Math.Clamp(rendimiento + _faker.Random.Int(-3, 1), 2, 10);
					Registrar(periodo, fecha, nota);

					if (nota >= Calificacion.NOTA_APROBACION)
					{
						return nota;
					}
				}

				var recuperatorio = adeuda ? NotaDesaprobada() : _faker.Random.Int(4, 8);
				Registrar(periodo, fechaRecuperatorio, recuperatorio, esRecuperatorio: true);

				return recuperatorio;
			}

			void Registrar(Periodo periodo, DateTime fecha, double nota, string? observacion = null, bool esRecuperatorio = false)
			{
				fecha = DiaHabil(fecha.AddDays(corrimiento));

				if (fecha <= DateTime.Today)
				{
					inscripcionEn(fecha)?.RegistrarCalificacion(materiaID, fecha, periodo, esRecuperatorio, nota, observacion);
				}
			}

			void RegistrarAusencia(Periodo periodo, DateTime fecha)
			{
				fecha = DiaHabil(fecha.AddDays(corrimiento));

				if (fecha <= DateTime.Today)
				{
					inscripcionEn(fecha)?.RegistrarInasistenciaAExamen(materiaID, fecha, periodo, esRecuperatorio: false, "No se presentó.");
				}
			}
		}

		int NotaAprobada() => _faker.Random.Int(6, 8);
		int NotaDesaprobada() => _faker.Random.Int(2, 5);
	}
	#endregion

	#region Planillas de asistencia
	/// <summary>
	/// Planillas de los últimos días de clase, abiertas salvo la más vieja, y una muestra cerrada de
	/// mayo y septiembre de cada ciclo.
	/// </summary>
	private async Task<List<PlanillaAsistencia>> SembrarPlanillasAsync(
		List<CursoSembrado> cursos,
		List<Cursante> cursantes,
		PlantelDocente plantel)
	{
		var planillas = new List<PlanillaAsistencia>();
		var porDivision = cursantes.ToLookup(cursante => cursante.DivisionID);
		var recientes = UltimosDiasDeClase();

		foreach (var division in cursos.SelectMany(curso => curso.Divisiones).Select(x => x.Division))
		{
			for (var ciclo = PRIMER_CICLO; ciclo <= CICLO_ACTUAL; ciclo++)
			{
				// Sin preceptor no se puede abrir planilla: la división vacante conserva las de los
				// ciclos anteriores, que tomó quien ocupaba el cargo.
				var preceptor = division.Preceptor ?? (ciclo < CICLO_ACTUAL ? plantel.Preceptores[^1].Id : (Guid?) null);

				if (preceptor is null)
				{
					continue;
				}

				var inscriptos = porDivision[division.Id]
					.Where(x => x.CicloLectivo.Periodo == ciclo.ToString())
					.ToList();

				var muestra = DiasHabilesDesde(new DateTime(ciclo, 5, 11), 3)
					.Concat(DiasHabilesDesde(new DateTime(ciclo, 9, 14), 2))
					.Where(fecha => fecha < DateTime.Today);

				foreach (var fecha in ciclo == CICLO_ACTUAL ? muestra.Union(recientes) : muestra)
				{
					var enLista = inscriptos
						.Where(x => x.FechaInicio.Date <= fecha && (x.FechaFin is null || x.FechaFin.Value.Date >= fecha))
						.Select(x => x.Id)
						.ToList();

					if (enLista.Count == 0)
					{
						continue;
					}

					// Nace completa, con todos en Presente y un registro por cursante.
					var planilla = PlanillaAsistencia.Abrir(division.Id, fecha, preceptor.Value, enLista);
					MarcarAlgunasInasistencias(planilla, enLista);

					// Hay de los dos estados para probar que una planilla cerrada no se modifica y que
					// se puede reabrir.
					if (fecha <= recientes.DefaultIfEmpty(DateTime.Today).First())
					{
						planilla.Cerrar();
					}

					planillas.Add(planilla);
				}
			}
		}

		await GuardarEnLotesAsync(_unidadDeTrabajo.PlanillasAsistencia, planillas);
		_logger.LogInformation("Planillas de asistencia sembradas: {Cantidad}.", planillas.Count);

		return planillas;
	}

	private void MarcarAlgunasInasistencias(PlanillaAsistencia planilla, List<Guid> idsDeCursantes)
	{
		foreach (var cursanteID in idsDeCursantes)
		{
			switch (_faker.Random.Int(1, 20))
			{
				case 1:
					planilla.MarcarInasistencia(cursanteID, "Sin aviso.");
					break;
				case 2:
					planilla.MarcarAusencia(cursanteID, "Con certificado médico.");
					break;
				case 3:
					planilla.MarcarTardanza(cursanteID, TimeSpan.FromMinutes(_faker.Random.Int(5, 25)));
					break;
				default:
					// Queda Presente, que es como nació el registro.
					break;
			}
		}
	}

	/// <summary>
	/// Los últimos días hábiles de clase hasta ayer, del más viejo al más reciente. Nunca hoy —para
	/// poder abrir la planilla del día a mano— ni fuera del ciclo.
	/// </summary>
	private static List<DateTime> UltimosDiasDeClase()
	{
		var ayer = DateTime.Today.AddDays(-1);
		var cierre = FinDeClases(CICLO_ACTUAL);
		var dias = new List<DateTime>();

		for (var fecha = ayer < cierre ? ayer : cierre;
			dias.Count < DIAS_DE_ASISTENCIA && fecha >= InicioDeClases(CICLO_ACTUAL);
			fecha = fecha.AddDays(-1))
		{
			if (DiaHabil(fecha) == fecha)
			{
				dias.Insert(0, fecha);
			}
		}

		return dias;
	}

	private static IEnumerable<DateTime> DiasHabilesDesde(DateTime desde, int cantidad)
	{
		var fecha = DiaHabil(desde);

		for (var i = 0; i < cantidad; i++)
		{
			yield return fecha;
			fecha = DiaHabil(fecha.AddDays(1));
		}
	}
	#endregion

	#region Guardado por lotes
	private const int AGREGADOS_POR_LOTE = 10;

	/// <summary>
	/// Guarda de a pocos agregados y deja de rastrear los ya guardados.
	/// </summary>
	/// <remarks>
	/// <c>GuardarCambiosAsync</c> busca, por cada entidad interna nueva, su raíz entre todas las
	/// rastreadas: con las miles de notas del alumnado en un solo guardado el costo es cuadrático y
	/// la siembra pasa de segundos a minutos. Sólo sirve para lo que no se vuelve a modificar.
	/// </remarks>
	private async Task GuardarEnLotesAsync<TEntity>(IRepository<TEntity> repositorio, IEnumerable<TEntity> agregados)
		where TEntity : Entity
	{
		foreach (var lote in agregados.Chunk(AGREGADOS_POR_LOTE))
		{
			_contexto.ChangeTracker.Clear();
			AdjuntarDatosDeReferencia();

			await repositorio.AgregarRangoAsync(lote);
			await _unidadDeTrabajo.GuardarCambiosAsync();
		}

		_contexto.ChangeTracker.Clear();
		AdjuntarDatosDeReferencia();
	}
	#endregion

	#region Tipos de apoyo
	/// <summary>Qué cursó un alumno en un ciclo y cómo le fue.</summary>
	/// <param name="Curso">Posición en <see cref="EscuelaDemo.Cursos"/>.</param>
	/// <param name="Pendientes">Materias con que terminó el ciclo sin aprobar.</param>
	private sealed record Cursada(int Ciclo, int Curso, string Letra, bool EsRecursante, int Pendientes);

	/// <summary>Cuándo dejó la escuela quien ya no está, y si fue por haberla terminado.</summary>
	private sealed record Salida(DateTime Fecha, bool Egresa);

	private sealed record AlumnadoSembrado(List<Alumno> Alumnos, List<Cursante> Cursantes);

	/// <summary>Reloj del dominio detenido en una fecha, para fechar hechos pasados.</summary>
	private sealed class RelojFijo : IReloj
	{
		public RelojFijo(DateTime hoy) => Hoy = hoy.Date;

		public DateTime Hoy { get; }
	}
	#endregion
}
