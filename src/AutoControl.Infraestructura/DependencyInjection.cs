using AutoControl.Infraestructura.Correo;
using AutoControl.Negocio.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AutoControl.Infraestructura;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructuraCorreo(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<OpcionesSmtp>(configuracion.GetSection(OpcionesSmtp.Seccion));
        services.AddTransient<IEmailService, SmtpEmailService>();
        return services;
    }
}
