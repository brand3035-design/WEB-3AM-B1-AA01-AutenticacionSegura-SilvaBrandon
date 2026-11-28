using System.Security.Claims;
using AutoControl.Datos.Entidades;
using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Interfaces;
using AutoControl.Negocio.Modelos;
using Microsoft.AspNetCore.Identity;

namespace AutoControl.Negocio.Servicios;

/// <summary>
/// Operaciones sobre la PROPIA cuenta. El usuario se obtiene siempre de la
/// cookie autenticada (ClaimsPrincipal), nunca de un id enviado por formulario,
/// por eso nadie puede consultar o modificar el perfil de otra persona.
/// </summary>
public class PerfilService : IPerfilService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public PerfilService(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<PerfilDto?> ObtenerPerfilAsync(ClaimsPrincipal usuarioActual)
    {
        var usuario = await _userManager.GetUserAsync(usuarioActual);
        if (usuario is null) return null;

        var roles = await _userManager.GetRolesAsync(usuario);
        return new PerfilDto(usuario.Id, usuario.NombreCompleto, usuario.Email ?? string.Empty,
            roles.ToList(), usuario.FechaRegistro);
    }

    public async Task<Resultado> ActualizarNombreAsync(ClaimsPrincipal usuarioActual, string nombreCompleto)
    {
        var usuario = await _userManager.GetUserAsync(usuarioActual);
        if (usuario is null) return Resultado.Fallo("Sesión no válida.");

        usuario.NombreCompleto = nombreCompleto.Trim();
        var resultado = await _userManager.UpdateAsync(usuario);

        return resultado.Succeeded
            ? Resultado.Ok()
            : Resultado.Fallo(resultado.Errors.Select(e => e.Description));
    }

    public async Task<Resultado> CambiarContrasenaAsync(ClaimsPrincipal usuarioActual, string contrasenaActual, string nuevaContrasena)
    {
        var usuario = await _userManager.GetUserAsync(usuarioActual);
        if (usuario is null) return Resultado.Fallo("Sesión no válida.");

        // ChangePasswordAsync verifica la contraseña actual contra el hash guardado.
        // Si no coincide devuelve PasswordMismatch y NO modifica nada.
        var resultado = await _userManager.ChangePasswordAsync(usuario, contrasenaActual, nuevaContrasena);
        if (!resultado.Succeeded)
        {
            return Resultado.Fallo(resultado.Errors.Select(e => e.Description));
        }

        // El cambio renueva el SecurityStamp (cierra otras sesiones abiertas);
        // se vuelve a emitir la cookie solo para la sesión actual.
        await _signInManager.RefreshSignInAsync(usuario);
        return Resultado.Ok();
    }
}
