using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AutoControl.Datos;

/// <summary>
/// Registro de la capa de datos en el contenedor de dependencias.
/// Así la capa de presentación no necesita conocer detalles de EF Core.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AgregarCapaDatos(this IServiceCollection services, string cadenaConexion)
    {
        services.AddDbContext<AppDbContext>(opciones =>
            opciones.UseSqlServer(cadenaConexion));

        return services;
    }

    /// <summary>
    /// Indica a Identity que guarde usuarios, roles y tokens en SQL Server
    /// a través de AppDbContext.
    /// </summary>
    public static IdentityBuilder UsarPersistenciaSqlServer(this IdentityBuilder builder)
    {
        return builder.AddEntityFrameworkStores<AppDbContext>();
    }
}
