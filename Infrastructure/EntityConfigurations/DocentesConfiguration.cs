using Domain.Docentes;
using Domain.Personas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.EntityConfigurations;

internal class DocentesConfiguration : IEntityTypeConfiguration<Docente>
{
	internal const string IX_DOCENTE_LEGAJO = "IX_DOCENTE_LEGAJO";
	internal const string IX_DOCENTE_CUIL = "IX_DOCENTE_CUIL";

	public void Configure(EntityTypeBuilder<Docente> builder)
	{
		ConfigureTableDocentes(builder);
	}

	private void ConfigureTableDocentes(EntityTypeBuilder<Docente> builder)
	{
		builder.HasBaseType(typeof(Persona));

		builder.ToTable("docente");

		// PK/FK de herencia TPT: ver nota en PersonasConfiguration.ConfigureTablePersonas.
		// No se puede nombrar la PK por tabla (HasKey no admite llamarse en un tipo
		// derivado: EF lanza InvalidOperationException) ni la FK de herencia
		// docente->persona (no existe como IMutableForeignKey durante Configure();
		// EF la crea recién al finalizar el modelo). Quedan con el nombre de EF
		// por convención (PK_docente / FK_docente_persona_persona_id).
		builder.Property(x => x.Legajo)
			   .HasColumnName("legajo")
			   .HasMaxLength(6)
			   .IsUnicode(false)
			   .IsRequired();

		builder.Property(x => x.CUIL)
			   .HasColumnName("cuil")
			   .HasMaxLength(11)
			   .IsUnicode(false)
			   .IsRequired();

		// ÍNDICES ÚNICOS: la unicidad de legajo y CUIL era sólo un Existe* en Core, con carrera entre
		// la consulta y el guardado. Los nombres son los que UnitOfWork traduce a la excepción de
		// negocio: cambiarlos acá exige cambiarlos allá.
		builder.HasIndex(x => x.Legajo)
			   .IsUnique()
			   .HasDatabaseName(IX_DOCENTE_LEGAJO);

		builder.HasIndex(x => x.CUIL)
			   .IsUnique()
			   .HasDatabaseName(IX_DOCENTE_CUIL);

		builder.OwnsOne(x => x.Periodo, periodoBuilder => periodoBuilder.ConfigurarPeriodo());

		// Activo se deriva de Periodo (sin fecha de baja): no tiene columna propia. Las consultas de
		// activos filtran por fecha_fin, porque EF no traduce la propiedad calculada.
		builder.Ignore(x => x.Activo);

		// FK_PUESTO_DOCENTE
		builder.HasMany(x => x.Puestos)
			   .WithOne()
			   .HasForeignKey(x => x.DocenteID)
			   .HasConstraintName("FK_PUESTO_DOCENTE")
			   .OnDelete(DeleteBehavior.Cascade);

		builder.Navigation(x => x.Puestos)
			   .UsePropertyAccessMode(PropertyAccessMode.Field);
	}
}
