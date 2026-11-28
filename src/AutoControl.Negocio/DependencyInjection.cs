using AutoControl.Negocio.Interfaces;
using AutoControl.Negocio.Servicios;
using Microsoft.Extensions.DependencyInjection;

namespace AutoControl.Negocio;

public static class DependencyInjection
{
    public static IServiceCollection AgregarCapaNegocio(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPerfilService, PerfilService>();
        services.AddScoped<IAdminUsuariosService, AdminUsuariosService>();
        return services;
    }
}
