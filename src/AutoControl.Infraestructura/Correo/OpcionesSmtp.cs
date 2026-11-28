namespace AutoControl.Infraestructura.Correo;

/// <summary>
/// Configuración SMTP. Se enlaza con la sección "Smtp" de la configuración.
/// Usuario y Contrasena NUNCA van en appsettings.json: se cargan desde
/// User Secrets (desarrollo) o variables de entorno (despliegue).
/// </summary>
public class OpcionesSmtp
{
    public const string Seccion = "Smtp";

    public string Servidor { get; set; } = "smtp.gmail.com";
    public int Puerto { get; set; } = 587;
    public bool UsarStartTls { get; set; } = true;
    public string Usuario { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
    public string CorreoRemitente { get; set; } = string.Empty;
    public string NombreRemitente { get; set; } = "AutoControl 360";
}
