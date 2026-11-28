using AutoControl.Negocio.Interfaces;
using AutoControl.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoControl.Web.Controllers;

/// <summary>Perfil propio. Todas las acciones exigen usuario autenticado.</summary>
[Authorize]
public class PerfilController : Controller
{
    private readonly IPerfilService _perfilService;

    public PerfilController(IPerfilService perfilService)
    {
        _perfilService = perfilService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var perfil = await _perfilService.ObtenerPerfilAsync(User);
        if (perfil is null) return Challenge();

        return View(new PerfilViewModel
        {
            Perfil = perfil,
            EditarNombre = new EditarNombreViewModel { NombreCompleto = perfil.NombreCompleto }
        });
    }

    [HttpPost]
    public async Task<IActionResult> ActualizarNombre([Bind(Prefix = "EditarNombre")] EditarNombreViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _perfilService.ActualizarNombreAsync(User, modelo.NombreCompleto);
        TempData[resultado.Exitoso ? "Exito" : "Error"] =
            resultado.Exitoso ? "Datos actualizados." : string.Join(" ", resultado.Errores);

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult CambiarContrasena() => View(new CambiarContrasenaViewModel());

    [HttpPost]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _perfilService.CambiarContrasenaAsync(User, modelo.ContrasenaActual, modelo.NuevaContrasena);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores)
            {
                ModelState.AddModelError(string.Empty, error);
            }
            return View(new CambiarContrasenaViewModel()); // no se devuelven contraseñas al formulario
        }

        TempData["Exito"] = "Contraseña cambiada correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
