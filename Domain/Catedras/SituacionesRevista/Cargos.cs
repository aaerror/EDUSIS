namespace Domain.Catedras.SituacionesRevista;

public static class Cargos
{
	/// <summary>
	/// El cargo de mayor jerarquía entre <paramref name="cargos"/>: Titular, después Interino,
	/// después Suplente. Nulo si no hay ninguno.
	/// </summary>
	/// <remarks>
	/// Un docente puede revistar con cargos distintos en cátedras distintas (titular en una, suplente
	/// en otra); para lo que depende del cargo de la persona, y no de una cátedra, manda el de mayor
	/// jerarquía.
	/// <para>
	/// El orden se declara acá y no se deduce del valor del enum: <see cref="Cargo"/> es
	/// <c>Titular = 0, Suplente, Interino</c>, así que comparar valores pone al suplente por encima del
	/// interino.
	/// </para>
	/// </remarks>
	public static Cargo? DeMayorJerarquia(IEnumerable<Cargo> cargos)
	{
		var presentes = cargos.ToHashSet();

		foreach (var cargo in JERARQUIA)
		{
			if (presentes.Contains(cargo))
			{
				return cargo;
			}
		}

		return null;
	}

	/// <summary>De mayor a menor jerarquía.</summary>
	private static readonly Cargo[] JERARQUIA = { Cargo.Titular, Cargo.Interino, Cargo.Suplente };
}
