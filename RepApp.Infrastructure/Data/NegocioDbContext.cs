using Microsoft.EntityFrameworkCore;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;

namespace RepApp.Infrastructure.Data;

public class NegocioDbContext : DbContext
{
    public DbSet<HojaDeRuta> HojasDeRuta { get; set; } = null!;
    public DbSet<HojaDeRutaServicio> HojasDeRutaServicios { get; set; } = null!;

    public NegocioDbContext(DbContextOptions<NegocioDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure HojaDeRuta entity (Aggregate Root)
        modelBuilder.Entity<HojaDeRuta>(entity =>
        {
            entity.ToTable("hojas_de_ruta");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.Fecha)
                .HasColumnName("fecha")
                .HasColumnType("date")
                .IsRequired();
            
            entity.HasIndex(e => e.Fecha).HasDatabaseName("idx_hojas_ruta_fecha");
            
            entity.Property(e => e.TecnicoId)
                .HasColumnName("tecnico_id");
            
            // Note: No FK constraint because tecnico_id references Usuario in another database
            // Validation is done at application layer
            entity.HasIndex(e => e.TecnicoId).HasDatabaseName("idx_hojas_ruta_tecnico");
            
            entity.Property(e => e.Estado)
                .HasColumnName("estado")
                .HasMaxLength(20)
                .HasConversion(
                    v => v.ToString().ToLower(),
                    v => (EstadoHojaDeRuta)Enum.Parse(typeof(EstadoHojaDeRuta), v, true))
                .IsRequired();
            
            entity.HasIndex(e => e.Estado).HasDatabaseName("idx_hojas_ruta_estado");
            
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone")
                .HasConversion(
                    v => v,
                    v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
                .IsRequired();
            
            entity.Property(e => e.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamp with time zone")
                .HasConversion(
                    v => v,
                    v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
                .IsRequired();

            // Configure one-to-many relationship with HojaDeRutaServicio
            // The relationship is configured on the HojaDeRutaServicio side
        });

        // Configure HojaDeRutaServicio entity (Child entity)
        modelBuilder.Entity<HojaDeRutaServicio>(entity =>
        {
            entity.ToTable("hojas_de_ruta_servicios");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.HojaDeRutaId)
                .HasColumnName("hoja_de_ruta_id")
                .IsRequired();
            
            entity.HasIndex(e => e.HojaDeRutaId).HasDatabaseName("idx_servicios_hoja_ruta");
            
            // Configure the relationship explicitly - HojaDeRutaId is the FK
            entity.HasOne(e => e.HojaDeRuta)
                .WithMany(h => h.Servicios)
                .HasForeignKey(e => e.HojaDeRutaId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.Property(e => e.Orden)
                .HasColumnName("orden")
                .IsRequired();
            
            entity.HasIndex(e => new { e.HojaDeRutaId, e.Orden })
                .HasDatabaseName("idx_servicios_hoja_orden")
                .IsUnique();
            
            entity.Property(e => e.ClienteNombre)
                .HasColumnName("cliente_nombre")
                .HasMaxLength(255)
                .IsRequired();
            
            entity.Property(e => e.ClienteDireccion)
                .HasColumnName("cliente_direccion")
                .HasMaxLength(500)
                .IsRequired();
            
            entity.Property(e => e.ClienteTelefono)
                .HasColumnName("cliente_telefono")
                .HasMaxLength(50);
            
            entity.Property(e => e.RangoHorario)
                .HasColumnName("rango_horario")
                .HasMaxLength(100);
            
            entity.Property(e => e.TipoEquipo)
                .HasColumnName("tipo_equipo")
                .HasMaxLength(100)
                .IsRequired();
            
            entity.Property(e => e.Marca)
                .HasColumnName("marca")
                .HasMaxLength(100);
            
            entity.Property(e => e.Modelo)
                .HasColumnName("modelo")
                .HasMaxLength(100);
            
            entity.Property(e => e.EnGarantia)
                .HasColumnName("en_garantia")
                .IsRequired();
            
            entity.Property(e => e.DefectoManifestado)
                .HasColumnName("defecto_manifestado")
                .HasColumnType("text");
            
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();
            
            entity.Property(e => e.UpdatedAt)
                .HasColumnName("updated_at")
                .IsRequired();
        });
    }
}
