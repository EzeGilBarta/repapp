using Microsoft.EntityFrameworkCore;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;

namespace RepApp.Infrastructure.Data;

public class SecurityDbContext : DbContext
{
    public DbSet<Rol> Roles { get; set; } = null!;
    public DbSet<Usuario> Usuarios { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;

    public SecurityDbContext(DbContextOptions<SecurityDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Rol entity
        modelBuilder.Entity<Rol>(entity =>
        {
            entity.ToTable("roles");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.Nombre)
                .HasColumnName("nombre")
                .HasMaxLength(50)
                .IsRequired();
            
            entity.HasIndex(e => e.Nombre).IsUnique().HasDatabaseName("idx_roles_nombre");
            
            entity.Property(e => e.Descripcion)
                .HasColumnName("descripcion")
                .HasMaxLength(255);
            
            entity.Property(e => e.Activo)
                .HasColumnName("activo")
                .IsRequired();
            
            entity.HasIndex(e => e.Activo).HasDatabaseName("idx_roles_activo");
            
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();
        });

        // Configure Usuario entity
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            // Configure Email value object conversion
            entity.Property(e => e.Email)
                .HasColumnName("email")
                .HasMaxLength(255)
                .IsRequired()
                .HasConversion(
                    email => email.Value,
                    value => RepApp.Domain.ValueObjects.Email.Crear(value));
            
            entity.HasIndex(e => e.Email).IsUnique().HasDatabaseName("idx_usuarios_email");
            
            entity.Property(e => e.PasswordHash)
                .HasColumnName("password_hash")
                .HasMaxLength(255)
                .IsRequired();
            
            entity.Property(e => e.Nombre)
                .HasColumnName("nombre")
                .HasMaxLength(100)
                .IsRequired();
            
            entity.Property(e => e.Apellido)
                .HasColumnName("apellido")
                .HasMaxLength(100)
                .IsRequired();
            
            entity.Property(e => e.RolId)
                .HasColumnName("rol_id")
                .IsRequired();
            
            entity.Property(e => e.Activo)
                .HasColumnName("activo")
                .IsRequired();
            
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();
            
            entity.Property(e => e.UpdatedAt)
                .HasColumnName("updated_at")
                .IsRequired();
            
            // Foreign key relationship
            entity.HasOne(e => e.Rol)
                .WithMany()
                .HasForeignKey(e => e.RolId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // Indexes
            entity.HasIndex(e => e.RolId).HasDatabaseName("idx_usuarios_rol");
            entity.HasIndex(e => e.Activo).HasDatabaseName("idx_usuarios_activo");
        });

        // Configure RefreshToken entity
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            
            entity.Property(e => e.UsuarioId)
                .HasColumnName("usuario_id")
                .IsRequired();
            
            entity.Property(e => e.TokenHash)
                .HasColumnName("token_hash")
                .HasMaxLength(255)
                .IsRequired();
            
            entity.HasIndex(e => e.TokenHash).IsUnique().HasDatabaseName("idx_refresh_tokens_hash");
            
            entity.Property(e => e.ExpiresAt)
                .HasColumnName("expires_at")
                .IsRequired();
            
            entity.HasIndex(e => e.ExpiresAt).HasDatabaseName("idx_refresh_tokens_expires");
            
            entity.Property(e => e.Revoked)
                .HasColumnName("revoked")
                .IsRequired();
            
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();
            
            // Foreign key relationship
            entity.HasOne(e => e.Usuario)
                .WithMany()
                .HasForeignKey(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // Index
            entity.HasIndex(e => e.UsuarioId).HasDatabaseName("idx_refresh_tokens_usuario");
        });
    }
}
