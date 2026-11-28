namespace AutoControl.Negocio.Comun;

/// <summary>
/// Valores de la política de seguridad. Se centralizan aquí para que
/// Program.cs (configuración) y los mensajes al usuario usen los mismos números.
/// </summary>
public static class OpcionesSeguridad
{
    public const int LongitudMinimaContrasena = 8;
    public const int IntentosFallidosPermitidos = 5;
    public const int MinutosBloqueo = 5;
    public const int MinutosVigenciaTokenRecuperacion = 30;
    public const int MinutosSesionNormal = 30;
    public const int DiasRecordarme = 7;
    public const int IteracionesPbkdf2 = 210_000;
}
