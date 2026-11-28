using System.Security.Claims;
using AutoControl.Datos;
using AutoControl.Negocio.Interfaces;
using AutoControl.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoControl.Web.Controllers;

/// <summary>
/// Páginas administrativas. La protección está en el SERVIDOR:
/// si un Cliente escribe /Admin en la barra de direcciones o envía un POST
/// fabricado, ASP.NET Core responde con "Acceso denegado" (403).
/// Ocultar el enlace del menú es solo una ayuda visual.
/// </summary>
[Authorize(Roles = Roles.Administrador)]
public class AdminController : Controller
{
    private readonly IAdminUsuariosService _adminService;

    public AdminController(IAdminUsuariosService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var usuarios = await _adminService.ListarAsync();
        return View(new AdminUsuariosViewModel
        {
            Usuarios = usuarios,
            IdUsuarioActual = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty
        });
    }

    [HttpPost]
    public async Task<IActionResult> CambiarRol(string id, string rol)
    {
        var resultado = await _adminService.CambiarRolAsync(User, id, rol);
        TempData[resultado.Exitoso ? "Exito" : "Error"] =
            resultado.Exitoso ? "Rol actualizado." : string.Join(" ", resultado.Errores);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado(string id, bool habilitar)
    {
        var resultado = await _adminService.CambiarEstadoAsync(User, id, habilitar);
        TempData[resultado.Exitoso ? "Exito" : "Error"] =
            resultado.Exitoso
                ? (habilitar ? "Cuenta habilitada." : "Cuenta deshabilitada.")
                : string.Join(" ", resultado.Errores);
        return RedirectToAction(nameof(Index));
    }
}
