namespace AutoControl.Negocio.Interfaces;

/// <summary>
/// Contrato para enviar correos. La capa de negocio solo "solicita" el envío;
/// la implementación real (SMTP con MailKit) vive en la capa de Infraestructura.
/// </summary>
public interface IEmailService
{
    Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, string cuerpoTexto,
        CancellationToken cancellationToken = default);
}
