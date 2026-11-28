namespace AutoControl.Negocio.Modelos;

/// <summary>
/// Datos de registro. NO tiene propiedad de rol: el rol lo decide el servicio
/// (siempre Cliente), así se evita que alguien envíe "Rol=Administrador" en el formulario.
/// </summary>
public record RegistroDto(string NombreCompleto, string Correo, string Contrasena);

public record PerfilDto(
    string Id,
    string NombreCompleto,
    string Correo,
    IReadOnlyList<string> Roles,
    DateTime FechaRegistro);

public record UsuarioListadoDto(
    string Id,
    string NombreCompleto,
    string Correo,
    string Rol,
    bool Habilitado,
    bool BloqueadoTemporalmente,
    DateTime FechaRegistro);
