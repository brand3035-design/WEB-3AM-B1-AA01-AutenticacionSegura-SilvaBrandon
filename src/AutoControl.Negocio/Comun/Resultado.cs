namespace AutoControl.Negocio.Comun;

/// <summary>
/// Resultado simple de una operación de negocio: éxito o lista de errores
/// que la capa de presentación puede mostrar al usuario.
/// </summary>
public class Resultado
{
    public bool Exitoso { get; }
    public IReadOnlyList<string> Errores { get; }

    protected Resultado(bool exitoso, IEnumerable<string>? errores = null)
    {
        Exitoso = exitoso;
        Errores = (errores ?? Enumerable.Empty<string>()).ToList();
    }

    public static Resultado Ok() => new(true);
    public static Resultado Fallo(params string[] errores) => new(false, errores);
    public static Resultado Fallo(IEnumerable<string> errores) => new(false, errores);
}

/// <summary>Resultado posible de un intento de inicio de sesión.</summary>
public enum ResultadoLogin
{
    Exitoso,
    /// <summary>Correo o contraseña incorrectos, o cuenta deshabilitada (mensaje genérico).</summary>
    CredencialesInvalidas,
    /// <summary>Bloqueo temporal por demasiados intentos fallidos.</summary>
    Bloqueado
}
