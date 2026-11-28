using System.Security.Claims;
using AutoControl.Datos;
using AutoControl.Datos.Entidades;
using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Interfaces;
using AutoControl.Negocio.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace AutoControl.Negocio.Servicios;

/// <summary>
/// Administración de usuarios. Además de la protección [Authorize(Roles = "Administrador")]
/// del controlador, aquí se aplican las reglas que protegen al último administrador activo.
/// </summary>
public class AdminUsuariosService : IAdminUsuariosService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AdminUsuariosService> _logger;

    public AdminUsuariosService(UserManager<ApplicationUser> userManager, ILogger<AdminUsuariosService> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UsuarioListadoDto>> ListarAsync()
    {
        var usuarios = _userManager.Users
            .OrderBy(u => u.NombreCompleto)
            .ToList();

        var lista = new List<UsuarioListadoDto>(usuarios.Count);
        foreach (var u in usuarios)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var bloqueado = u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow;

            lista.Add(new UsuarioListadoDto(
                u.Id,
                u.NombreCompleto,
                u.Email ?? string.Empty,
                roles.FirstOrDefault() ?? "(sin rol)",
                u.Habilitado,
                bloqueado,
                u.FechaRegistro));
        }

        return lista;
    }

    public async Task<Resultado> CambiarRolAsync(ClaimsPrincipal administradorActual, string idUsuario, string nuevoRol)
    {
        if (!Roles.Todos.Contains(nuevoRol))
        {
            return Resultado.Fallo("El rol indicado no existe.");
        }

        var usuario = await _userManager.FindByIdAsync(idUsuario);
        if (usuario is null) return Resultado.Fallo("Usuario no encontrado.");

        var rolesActuales = await _userManager.GetRolesAsync(usuario);
        if (rolesActuales.Count == 1 && rolesActuales[0] == nuevoRol)
        {
            return Resultado.Ok(); // sin cambios
        }

        // Regla: no quitar privilegios al último administrador activo.
        var esAdmin = rolesActuales.Contains(Roles.Administrador);
        if (esAdmin && nuevoRol != Roles.Administrador && usuario.Habilitado &&
            await ContarAdministradoresActivosAsync() <= 1)
        {
            return Resultado.Fallo("No se puede quitar el rol Administrador al último administrador activo.");
        }

        // Un usuario tiene un solo rol: se reemplaza el anterior.
        var quitar = await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
        if (!quitar.Succeeded) return Resultado.Fallo(quitar.Errors.Select(e => e.Description));

        var agregar = await _userManager.AddToRoleAsync(usuario, nuevoRol);
        if (!agregar.Succeeded) return Resultado.Fallo(agregar.Errors.Select(e => e.Description));

        _logger.LogInformation("Administrador {AdminId} cambió el rol del usuario {UserId} a {Rol}",
            _userManager.GetUserId(administradorActual), usuario.Id, nuevoRol);

        // No hace falta cerrar la sesión del usuario: el SecurityStampValidator
        // (configurado en Program.cs) vuelve a leer sus roles en la siguiente petición.
        return Resultado.Ok();
    }

    public async Task<Resultado> CambiarEstadoAsync(ClaimsPrincipal administradorActual, string idUsuario, bool habilitar)
    {
        var usuario = await _userManager.FindByIdAsync(idUsuario);
        if (usuario is null) return Resultado.Fallo("Usuario no encontrado.");

        if (usuario.Habilitado == habilitar) return Resultado.Ok();

        if (!habilitar)
        {
            // Regla: un administrador no puede deshabilitar su propia cuenta.
            if (usuario.Id == _userManager.GetUserId(administradorActual))
            {
                return Resultado.Fallo("No puedes deshabilitar tu propia cuenta.");
            }

            // Regla: no deshabilitar al último administrador activo.
            if (await _userManager.IsInRoleAsync(usuario, Roles.Administrador) &&
                await ContarAdministradoresActivosAsync() <= 1)
            {
                return Resultado.Fallo("No se puede deshabilitar al último administrador activo.");
            }
        }

        usuario.Habilitado = habilitar;
        var actualizacion = await _userManager.UpdateAsync(usuario);
        if (!actualizacion.Succeeded) return Resultado.Fallo(actualizacion.Errors.Select(e => e.Description));

        if (!habilitar)
        {
            // Invalida inmediatamente las cookies que el usuario tenga abiertas.
            await _userManager.UpdateSecurityStampAsync(usuario);
        }
        else
        {
            // Al rehabilitar se limpia cualquier bloqueo temporal pendiente.
            await _userManager.SetLockoutEndDateAsync(usuario, null);
            await _userManager.ResetAccessFailedCountAsync(usuario);
        }

        _logger.LogInformation("Administrador {AdminId} {Accion} la cuenta {UserId}",
            _userManager.GetUserId(administradorActual), habilitar ? "habilitó" : "deshabilitó", usuario.Id);

        return Resultado.Ok();
    }

    private async Task<int> ContarAdministradoresActivosAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync(Roles.Administrador);
        return admins.Count(a => a.Habilitado);
    }
}
