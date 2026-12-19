using Domain.Cursantes;
using Domain.Curriculas.Exceptions;
using Domain.Shared;

namespace Domain.Curriculas;

public sealed class Curricula : Entity
{
	public Guid CursoID { get; private set; } = Guid.Empty;
	public RangoFechas Periodo { get; private set; }


	#region CONSTRUCTOR
	private Curricula() { }

	private Curricula(Guid curriculaID)
		: base(curriculaID) { }

	private Curricula(
		Guid curriculaID,
		Guid unCurso,
		DateTime fechaInicio,
		DateTime? fechaFin)
			: this(curriculaID)
	{
		CursoID = unCurso;
		Periodo = fechaFin.HasValue ? RangoFechas.Create(fechaInicio, fechaFin.Value) : RangoFechas.Create(fechaInicio);
	}

	public Curricula(Guid unCurso, DateTime fechaInicio, DateTime? fechaFin)
		: this(Guid.NewGuid(), unCurso, fechaInicio, fechaFin) { }
	#endregion

	public bool EstaVigente() =>
		Periodo.EstaVigente();

	/// <summary>Días del año del ciclo en que rigió esta currícula, extremos incluidos.</summary>
	public int DiasEnCiclo(CicloLectivo ciclo)
	{
		var inicio = Periodo.FechaInicio.Date;
		var fin = Periodo.FechaFin?.Date ?? DateTime.MaxValue.Date;
		if (inicio.Year > ciclo.Año || fin.Year < ciclo.Año)
		{
			return 0;
		}

		var primerDia = new DateTime(ciclo.Año, 1, 1);
		var ultimoDia = new DateTime(ciclo.Año, 12, 31);
		var desde = inicio > primerDia ? inicio : primerDia;
		var hasta = fin < ultimoDia ? fin : ultimoDia;

		return (hasta - desde).Days + 1;
	}

	public void Desafectar() =>
		EstablecerFechaFinalizacion(Reloj.Hoy);

	public void EstablecerFechaFinalizacion(DateTime fechaFin)
	{
		if (!Periodo.EstaVigente())
		{
			throw new CurriculaNoVigenteException();
		}

		Periodo = Periodo.ActualizarFechaFin(fechaFin);
	}
}
