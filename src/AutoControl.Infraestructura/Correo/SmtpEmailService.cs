using AutoControl.Negocio.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AutoControl.Infraestructura.Correo;

/// <summary>
/// Envío REAL de correos mediante SMTP (MailKit). No es una simulación:
/// el mensaje se entrega al servidor SMTP configurado (por ejemplo Gmail)
/// y llega al buzón del destinatario.
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly OpcionesSmtp _opciones;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IOptions<OpcionesSmtp> opciones, ILogger<SmtpEmailService> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, string cuerpoTexto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_opciones.Usuario) || string.IsNullOrWhiteSpace(_opciones.Contrasena))
        {
            throw new InvalidOperationException(
                "SMTP no configurado: defina Smtp:Usuario y Smtp:Contrasena en User Secrets (ver README).");
        }

        var remitente = string.IsNullOrWhiteSpace(_opciones.CorreoRemitente)
            ? _opciones.Usuario
            : _opciones.CorreoRemitente;

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(_opciones.NombreRemitente, remitente));
        mensaje.To.Add(MailboxAddress.Parse(destinatario));
        mensaje.Subject = asunto;
        mensaje.Body = new BodyBuilder
        {
            HtmlBody = cuerpoHtml,
            TextBody = cuerpoTexto
        }.ToMessageBody();

        using var cliente = new SmtpClient();

        var seguridad = _opciones.UsarStartTls
            ? SecureSocketOptions.StartTls          // puerto 587
            : SecureSocketOptions.SslOnConnect;     // puerto 465

        await cliente.ConnectAsync(_opciones.Servidor, _opciones.Puerto, seguridad, cancellationToken);
        await cliente.AuthenticateAsync(_opciones.Usuario, _opciones.Contrasena, cancellationToken);
        await cliente.SendAsync(mensaje, cancellationToken);
        await cliente.DisconnectAsync(true, cancellationToken);

        // Se registra solo el dominio del destinatario para no exponer datos personales.
        var dominio = destinatario.Contains('@') ? destinatario[(destinatario.IndexOf('@') + 1)..] : "?";
        _logger.LogInformation("Correo enviado por SMTP ({Servidor}) a un buzón de @{Dominio}", _opciones.Servidor, dominio);
    }
}
