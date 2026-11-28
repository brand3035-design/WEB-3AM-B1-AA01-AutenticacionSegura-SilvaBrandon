namespace AutoControl.Datos;

/// <summary>
/// Nombres de los roles del sistema. Se usan como constantes para evitar
/// errores de escritura en [Authorize(Roles = ...)] y en los servicios.
/// </summary>
public static class Roles
{
    public const string Cliente = "Cliente";
    public const string Administrador = "Administrador";

    public static readonly string[] Todos = { Cliente, Administrador };
}
