using Microsoft.AspNetCore.Identity;

namespace AutoControl.Datos.Entidades;

/// <summary>
/// Usuario del sistema. Hereda de IdentityUser, que ya incluye:
/// Email, UserName, PasswordHash (hash PBKDF2 con sal), SecurityStamp,
/// LockoutEnd, AccessFailedCount, etc.
/// Solo se agregan los campos propios del caso de estudio.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Nombre visible del usuario.</summary>
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>
    /// Permite al administrador habilitar o deshabilitar la cuenta
    /// sin eliminarla. Una cuenta deshabilitada no puede iniciar sesión.
    /// </summary>
    public bool Habilitado { get; set; } = true;

    /// <summary>Fecha de registro en UTC.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
}
