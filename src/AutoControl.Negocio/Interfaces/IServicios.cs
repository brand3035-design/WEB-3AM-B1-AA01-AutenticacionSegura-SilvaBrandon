using System.Security.Claims;
using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Modelos;

namespace AutoControl.Negocio.Interfaces;

/// <summary>Registro, inicio/cierre de sesión y recuperación de cuenta.</summary>
public interface IAuthService
{
    Task<Resultado> RegistrarAsync(RegistroDto datos);

    Task<ResultadoLogin> IniciarSesionAsync(string correo, string contrasena, bool recordarme);

    /// <summary>Cierra la sesión y renueva el SecurityStamp para invalidar cookies copiadas.</summary>
    Task CerrarSesionAsync(ClaimsPrincipal usuarioActual);

    /// <summary>
    /// Genera el token de recuperación y envía el enlace al correo.
    /// <paramref name="construirEnlace"/> recibe (idUsuario, tokenCodificado) y devuelve
    /// la URL absoluta; así la capa de negocio no depende de las rutas MVC.
    /// Siempre termina "en silencio" aunque el correo no exista (no revela cuentas).
    /// </summary>
    Task SolicitarRecuperacionAsync(string correo, Func<string, string, string> construirEnlace);

    Task<Resultado> RestablecerContrasenaAsync(string idUsuario, string tokenCodificado, string nuevaContrasena);
}

/// <summary>Operaciones del usuario autenticado sobre su propia cuenta.</summary>
public interface IPerfilService
{
    Task<PerfilDto?> ObtenerPerfilAsync(ClaimsPrincipal usuarioActual);

    Task<Resultado> ActualizarNombreAsync(ClaimsPrincipal usuarioActual, string nombreCompleto);

    Task<Resultado> CambiarContrasenaAsync(ClaimsPrincipal usuarioActual, string contrasenaActual, string nuevaContrasena);
}

/// <summary>Operaciones exclusivas del Administrador.</summary>
public interface IAdminUsuariosService
{
    Task<IReadOnlyList<UsuarioListadoDto>> ListarAsync();

    Task<Resultado> CambiarRolAsync(ClaimsPrincipal administradorActual, string idUsuario, string nuevoRol);

    Task<Resultado> CambiarEstadoAsync(ClaimsPrincipal administradorActual, string idUsuario, bool habilitar);
}
