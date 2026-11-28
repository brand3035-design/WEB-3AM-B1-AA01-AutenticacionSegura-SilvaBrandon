using AutoControl.Negocio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoControl.Web.Controllers;

/// <summary>Área personal: accesible para Cliente y Administrador autenticados.</summary>
[Authorize]
public class AreaPersonalController : Controller
{
    private readonly IPerfilService _perfilService;

    public AreaPersonalController(IPerfilService perfilService)
    {
        _perfilService = perfilService;
    }

    public async Task<IActionResult> Index()
    {
        var perfil = await _perfilService.ObtenerPerfilAsync(User);
        if (perfil is null) return Challenge();
        return View(perfil);
    }
}
