using Microsoft.EntityFrameworkCore;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;

namespace RepApp.Infrastructure.Data;

public class MasterDbContext : DbContext
{
    public DbSet<Instalacion> Instalaciones { get; set; } = null!;
    public DbSet<BackupLog> BackupLogs { get; set; } = null!;

    public MasterDbContext(DbContextOptions<MasterDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Instalacion entity
        modelBuilder.Entity<Instalacion>(entity =>
        {
            entity.ToTable("instalaciones");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.NombreEmpresa)
                .HasColumnName("nombre_empresa")
                .HasMaxLength(255)
                .IsRequired();
            
            entity.Property(e => e.Slug)
                .HasColumnName("slug")
                .HasMaxLength(100)
                .IsRequired();
            
            entity.HasIndex(e => e.Slug).IsUnique();
            
            entity.Property(e => e.FechaInstalacion)
                .HasColumnName("fecha_instalacion")
                .IsRequired();
            
            entity.Property(e => e.Activa)
                .HasColumnName("activa")
                .IsRequired();
        });

        // Configure BackupLog entity
        modelBuilder.Entity<BackupLog>(entity =>
        {
            entity.ToTable("backup_logs");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.InstalacionId)
                .HasColumnName("instalacion_id")
                .IsRequired();
            
            entity.Property(e => e.Tipo)
                .HasColumnName("tipo")
                .HasMaxLength(20)
                .HasConversion<string>()
                .IsRequired();
            
            entity.Property(e => e.Fecha)
                .HasColumnName("fecha")
                .IsRequired();
            
            entity.Property(e => e.Estado)
                .HasColumnName("estado")
                .HasMaxLength(20)
                .HasConversion<string>()
                .IsRequired();
            
            entity.Property(e => e.RutaArchivo)
                .HasColumnName("ruta_archivo")
                .HasMaxLength(500);
            
            entity.Property(e => e.MensajeError)
                .HasColumnName("mensaje_error")
                .HasColumnType("text");
            
            // Foreign key relationship
            entity.HasOne(e => e.Instalacion)
                .WithMany()
                .HasForeignKey(e => e.InstalacionId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // Indexes
            entity.HasIndex(e => e.InstalacionId).HasDatabaseName("idx_backup_logs_instalacion");
            entity.HasIndex(e => e.Fecha).HasDatabaseName("idx_backup_logs_fecha");
        });
    }
}
