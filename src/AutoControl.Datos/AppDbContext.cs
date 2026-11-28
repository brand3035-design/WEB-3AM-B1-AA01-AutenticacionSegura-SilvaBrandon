using AutoControl.Datos.Entidades;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AutoControl.Datos;

/// <summary>
/// DbContext de la aplicación. IdentityDbContext crea las tablas
/// AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims,
/// AspNetUserLogins, AspNetUserTokens y AspNetRoleClaims.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Primero la configuración base de Identity (claves, índices, etc.)
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(u =>
        {
            u.Property(x => x.NombreCompleto)
                .HasMaxLength(100)
                .IsRequired();

            u.Property(x => x.FechaRegistro)
                .HasDefaultValueSql("GETUTCDATE()");
        });
    }
}
