using Domain.Alumnos;
using Domain.Asistencias;
using Domain.Catedras;
using Domain.Curriculas;
using Domain.Cursantes;
using Domain.Cursos;
using Domain.Divisiones;
using Domain.Docentes;
using Domain.Licencias;
using Domain.Materias;
using Domain.Personas;
using Domain.Usuarios;
using Infrastructure.EntityConfigurations;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public class EdusisDBContext : DbContext
{
	public DbSet<Persona> Personas { get; set; }
	public DbSet<Alumno> Alumnos { get; set; }
	public DbSet<Docente> Docentes { get; set; }
	public DbSet<Licencia> Licencias { get; set; }
	public DbSet<Curso> Cursos { get; set; }
	public DbSet<Curricula> Curriculas { get; set; }
	public DbSet<Rol> Rol { get; set; }
	public DbSet<Usuario> Usuarios { get; set; }
	public DbSet<Division> Divisiones { get; set; }
	public DbSet<Cursante> Cursantes { get; set; }
	public DbSet<Materia> Materias { get; set; }
	public DbSet<Catedra> Catedras { get; set; }
	public DbSet<PlanillaAsistencia> PlanillasAsistencia { get; set; }


	public EdusisDBContext(DbContextOptions options)
		: base(options)
	{
		AdjuntarDatosDeReferencia();
	}

	/// <summary>
	/// Adjunta los seis <see cref="Rol"/> estáticos como <c>Unchanged</c> al nacer el contexto.
	/// </summary>
	/// <remarks>
	/// <para>
	/// EF admite una sola instancia por clave en cada contexto. Sin esto, una consulta que incluye
	/// roles (la pantalla de Usuarios lista las cuentas con <c>Include(Roles)</c>) materializa
	/// <em>otro</em> objeto <see cref="Rol"/> con el mismo Id que la instancia estática, y el caso de
	/// uso que después crea una cuenta o asigna un rol con <c>Rol.DesdeId</c> falla en el
	/// <c>Add</c> con "another instance with the same key value is already being tracked". La app
	/// no podía crear cuentas ni asignar roles; las pruebas no lo veían porque lo hacían en un
	/// contexto recién abierto.
	/// </para>
	/// <para>
	/// Con los estáticos ya rastreados, la resolución de identidad de EF devuelve la instancia
	/// estática en toda consulta con seguimiento, y el <c>Add</c> la encuentra conocida. Es seguro
	/// compartirlas entre contextos porque <see cref="Rol"/> no tiene navegación inversa
	/// (<c>WithMany()</c> en <c>UsuariosConfiguration</c>): EF nunca escribe sobre ellas. Si algún
	/// día se le agrega una, esta decisión hay que revisarla.
	/// </para>
	/// </remarks>
	private void AdjuntarDatosDeReferencia() =>
		AttachRange(Domain.Usuarios.Rol.Admin,
					Domain.Usuarios.Rol.Direccion,
					Domain.Usuarios.Rol.Docente,
					Domain.Usuarios.Rol.Secretaria,
					Domain.Usuarios.Rol.Preceptoria,
					Domain.Usuarios.Rol.SecretariaAcademica);

	/// <summary>
	/// Olvida todo lo rastreado sin guardar y vuelve a adjuntar los roles estáticos. Un
	/// <c>ChangeTracker.Clear()</c> suelto también los soltaría, y la siguiente consulta con roles
	/// repetiría el choque de instancias que evita <see cref="AdjuntarDatosDeReferencia"/>.
	/// </summary>
	internal void DescartarCambios()
	{
		ChangeTracker.Clear();
		AdjuntarDatosDeReferencia();
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{


		/*modelBuilder.Entity<CicloLectivo>(builder =>
		{
			builder.ToTable("ciclo_lectivo");

			builder.Property<int>("ciclo_lectivo_id");

			// PK_CICLO-LECTIVO
			builder.HasKey("ciclo_lectivo_id")
				   .HasName("PK_CICLO-LECTIVO");

			builder.Property(x => x.Periodo)
				   .HasColumnName("periodo")
				   .HasColumnType("varchar")
				   .HasMaxLength(4)
				   .IsRequired();
		});*/

		//modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

		/*modelBuilder.ApplyConfiguration(new PersonasConfiguration());
		modelBuilder.ApplyConfiguration(new AlumnosConfiguration());
		modelBuilder.ApplyConfiguration(new DocentesConfigurations());
		modelBuilder.ApplyConfiguration(new CursosConfigurations());
		modelBuilder.ApplyConfiguration(new MateriasConfiguration());
		modelBuilder.ApplyConfiguration(new DivisionesConfigurations());
		modelBuilder.ApplyConfiguration(new UsuariosConfiguration());*/

		// Catálogo shared-type: CicloLectivo es VO de Cursante, no entidad de dominio (ver CicloLectivoConfiguration).
		modelBuilder.ConfigurarCatalogoCicloLectivo();

		modelBuilder.ApplyConfigurationsFromAssembly(typeof(EdusisDBContext).Assembly);
	}

	/// <summary>
	/// <c>rol</c> son <strong>datos de referencia</strong>: existen desde la migración y nunca se
	/// insertan en tiempo de ejecución. Antes de guardar, cualquier <see cref="Rol"/> que el
	/// <c>ChangeTracker</c> haya marcado como <c>Added</c> se degrada a <c>Unchanged</c>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Hace falta porque la atribución rol → permisos vive en código: los <see cref="Rol"/> son
	/// instancias estáticas de <c>Enumeration</c>, no entidades traídas de la base. Cuando un caso de
	/// uso hace <c>new Usuario(..., new List&lt;Rol&gt; { Rol.Docente })</c>, EF alcanza ese
	/// <c>Rol</c> por la navegación, lo ve desconectado y emite un <c>INSERT INTO rol</c> que choca
	/// contra <c>PK_ROL</c> — el rol ya está ahí.
	/// </para>
	/// <para>
	/// <c>Tools/EDUSIS.Seed</c> resolvía esto con un <c>AttachRange</c> de los seis roles antes de
	/// usarlos. El
	/// problema de esa solución es que obliga a recordarla: el primer caso de uso que asignó un rol
	/// sin pasar por el seeder —<c>RegistrarUsuarioAsync</c>, al empezar a usar el rol del request—
	/// volvió a chocar, y lo hizo contra la base, donde sólo lo ve una prueba end-to-end.
	/// </para>
	/// <para>
	/// Resolverlo acá lo resuelve para todos: el consumidor sigue construyendo con la instancia
	/// estática, que es lo natural, y la capa que conoce la persistencia es la que sabe que esa tabla
	/// no se escribe. No afecta a <c>usuario_rol</c>, que es la relación y sí se inserta.
	/// </para>
	/// <para>
	/// Con <see cref="AdjuntarDatosDeReferencia"/> los estáticos ya nacen <c>Unchanged</c>; esto
	/// queda como red para un <see cref="Rol"/> que no sea uno de ellos.
	/// </para>
	/// </remarks>
	private void NoInsertarDatosDeReferencia()
	{
		foreach (var entrada in ChangeTracker.Entries<Rol>().Where(x => x.State == EntityState.Added))
		{
			entrada.State = EntityState.Unchanged;
		}
	}

	public override int SaveChanges()
	{
		NoInsertarDatosDeReferencia();
		return base.SaveChanges();
	}

	public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
	{
		NoInsertarDatosDeReferencia();
		return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
	}
}