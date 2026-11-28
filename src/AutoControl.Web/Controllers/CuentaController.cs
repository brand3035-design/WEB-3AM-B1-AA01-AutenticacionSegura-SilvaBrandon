using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Interfaces;
using AutoControl.Negocio.Modelos;
using AutoControl.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoControl.Web.Controllers;

/// <summary>
/// Registro, login, logout y recuperación de contraseña.
/// Controlador "delgado": valida el formulario y delega todo a IAuthService.
/// Sus acciones son públicas, excepto Logout que exige [Authorize].
/// </summary>
public class CuentaController : Controller
{
    private const string MensajeLoginGenerico =
        "No fue posible iniciar sesión. Verifica tu correo y contraseña o inténtalo de nuevo en unos minutos.";

    private readonly IAuthService _authService;
    private readonly IConfiguration _configuracion;

    public CuentaController(IAuthService authService, IConfiguration configuracion)
    {
        _authService = authService;
        _configuracion = configuracion;
    }

    // ------------------------------------------------------------ Registro
    [HttpGet]
    public IActionResult Registro()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "AreaPersonal");
        return View(new RegistroViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Registro(RegistroViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _authService.RegistrarAsync(
            new RegistroDto(modelo.NombreCompleto, modelo.Correo, modelo.Contrasena));

        if (!resultado.Exitoso)
        {
            AgregarErrores(resultado);
            return View(modelo);
        }

        TempData["Exito"] = "Cuenta creada correctamente. Ya puedes iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    // --------------------------------------------------------------- Login
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "AreaPersonal");
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel modelo, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _authService.IniciarSesionAsync(modelo.Correo, modelo.Contrasena, modelo.Recordarme);

        if (resultado == ResultadoLogin.Exitoso)
        {
            // Solo se redirige a URLs locales (evita "open redirect").
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("Index", "AreaPersonal");
        }

        // Mensaje genérico: no revela si el correo existe, si la contraseña falló
        // o si la cuenta está bloqueada/deshabilitada.
        ModelState.AddModelError(string.Empty, MensajeLoginGenerico);
        modelo.Contrasena = string.Empty;
        return View(modelo);
    }

    // -------------------------------------------------------------- Logout
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _authService.CerrarSesionAsync(User);
        TempData["Exito"] = "Sesión cerrada correctamente.";
        return RedirectToAction("Index", "Home");
    }

    // ---------------------------------------------------- Olvidé contraseña
    [HttpGet]
    public IActionResult OlvideContrasena() => View(new OlvideContrasenaViewModel());

    [HttpPost]
    public async Task<IActionResult> OlvideContrasena(OlvideContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        await _authService.SolicitarRecuperacionAsync(modelo.Correo, ConstruirEnlaceRecuperacion);

        // Mismo mensaje exista o no la cuenta.
        return RedirectToAction(nameof(OlvideContrasenaConfirmacion));
    }

    [HttpGet]
    public IActionResult OlvideContrasenaConfirmacion() => View();

    // ------------------------------------------------- Restablecer contraseña
    [HttpGet]
    public IActionResult Restablecer(string? uid, string? token)
    {
        if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(token))
        {
            return View("EnlaceInvalido");
        }

        return View(new RestablecerContrasenaViewModel { Uid = uid, Token = token });
    }

    [HttpPost]
    public async Task<IActionResult> Restablecer(RestablecerContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _authService.RestablecerContrasenaAsync(modelo.Uid, modelo.Token, modelo.NuevaContrasena);
        if (!resultado.Exitoso)
        {
            AgregarErrores(resultado);
            return View(modelo);
        }

        TempData["Exito"] = "Tu contraseña fue actualizada. Inicia sesión con la nueva contraseña.";
        return RedirectToAction(nameof(Login));
    }

    // ------------------------------------------------------ Acceso denegado
    [HttpGet]
    public IActionResult AccesoDenegado(string? returnUrl = null)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // ----------------------------------------------------------- Auxiliares

    /// <summary>
    /// Arma el enlace absoluto que viaja en el correo.
    /// - En desarrollo usa el host actual (https://localhost:7180), que SOLO funciona
    ///   en el equipo donde corre la aplicación.
    /// - Si App:UrlPublica está configurada (despliegue), usa ese dominio público.
    /// </summary>
    private string ConstruirEnlaceRecuperacion(string idUsuario, string tokenCodificado)
    {
        var urlPublica = _configuracion["App:UrlPublica"];
        if (!string.IsNullOrWhiteSpace(urlPublica))
        {
            var ruta = Url.Action(nameof(Restablecer), "Cuenta", new { uid = idUsuario, token = tokenCodificado });
            return urlPublica.TrimEnd('/') + ruta;
        }

        return Url.Action(nameof(Restablecer), "Cuenta",
            new { uid = idUsuario, token = tokenCodificado }, protocol: Request.Scheme)!;
    }

    private void AgregarErrores(Resultado resultado)
    {
        foreach (var error in resultado.Errores)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }
}
