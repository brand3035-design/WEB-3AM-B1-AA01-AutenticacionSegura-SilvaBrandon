using System.Net;
using AutoControl.Negocio.Comun;

namespace AutoControl.Negocio.Servicios;

/// <summary>Contenido de los correos que envía el sistema.</summary>
internal static class PlantillasCorreo
{
    public static (string Asunto, string Html, string Texto) Recuperacion(string nombre, string enlace)
    {
        var nombreSeguro = WebUtility.HtmlEncode(nombre);
        var enlaceSeguro = WebUtility.HtmlEncode(enlace);
        var minutos = OpcionesSeguridad.MinutosVigenciaTokenRecuperacion;

        const string asunto = "AutoControl 360 - Restablecer contraseña";

        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;color:#1f2937">
              <h2 style="color:#0d6efd;margin-bottom:4px">AutoControl 360</h2>
              <p>Hola {nombreSeguro},</p>
              <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta.</p>
              <p style="margin:28px 0">
                <a href="{enlaceSeguro}"
                   style="background:#0d6efd;color:#fff;padding:12px 22px;border-radius:6px;text-decoration:none">
                  Crear nueva contraseña
                </a>
              </p>
              <p>El enlace vence en <strong>{minutos} minutos</strong> y solo puede usarse una vez.</p>
              <p style="color:#6b7280;font-size:13px">
                Si no solicitaste este cambio, ignora este mensaje: tu contraseña actual sigue siendo válida.
              </p>
            </div>
            """;

        var texto =
            $"Hola {nombre},\n\n" +
            "Recibimos una solicitud para restablecer la contraseña de tu cuenta en AutoControl 360.\n" +
            $"Abre este enlace para crear una nueva contraseña (vence en {minutos} minutos y solo se usa una vez):\n\n" +
            $"{enlace}\n\n" +
            "Si no solicitaste este cambio, ignora este mensaje.";

        return (asunto, html, texto);
    }
}
