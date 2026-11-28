using AutoControl.Datos.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AutoControl.Datos.Inicializacion;

/// <summary>
/// Inicialización controlada (seeding):
///  1. Aplica migraciones pendientes.
///  2. Crea los roles Cliente y Administrador si no existen.
///  3. Crea el administrador inicial SOLO si no existe ningún administrador,
///     leyendo correo y contraseña desde User Secrets / variables de entorno
///     (nunca desde el código ni desde appsettings.json).
/// </summary>
public static class InicializadorBaseDatos
{
    public static async Task InicializarAsync(IServiceProvider servicios)
    {
        using var scope = servicios.CreateScope();
        var sp = scope.ServiceProvider;

        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("InicializadorBaseDatos");
        var configuracion = sp.GetRequiredService<IConfiguration>();
        var db = sp.GetRequiredService<AppDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Migraciones
        await db.Database.MigrateAsync();

        // 2. Roles
        foreach (var rol in Roles.Todos)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
                logger.LogInformation("Rol creado: {Rol}", rol);
            }
        }

        // 3. Administrador inicial
        var administradores = await userManager.GetUsersInRoleAsync(Roles.Administrador);
        if (administradores.Count > 0)
        {
            return; // Ya existe al menos un administrador: no se toca nada.
        }

        var correo = configuracion["AdminInicial:Correo"];
        var contrasena = configuracion["AdminInicial:Contrasena"];
        var nombre = configuracion["AdminInicial:Nombre"] ?? "Administrador del sistema";

        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
        {
            logger.LogWarning(
                "No se creó el administrador inicial: configure AdminInicial:Correo y " +
                "AdminInicial:Contrasena en User Secrets o variables de entorno (ver README).");
            return;
        }

        var admin = await userManager.FindByEmailAsync(correo);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = correo,
                Email = correo,
                EmailConfirmed = true,
                NombreCompleto = nombre,
                Habilitado = true
            };

            var creacion = await userManager.CreateAsync(admin, contrasena);
            if (!creacion.Succeeded)
            {
                logger.LogError("No se pudo crear el administrador inicial: {Errores}",
                    string.Join("; ", creacion.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Administrador))
        {
            await userManager.AddToRoleAsync(admin, Roles.Administrador);
        }

        logger.LogInformation("Administrador inicial listo: {Correo}", correo);
    }
}
