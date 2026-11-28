using System.Security.Claims;
using System.Text;
using AutoControl.Datos;
using AutoControl.Datos.Entidades;
using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Interfaces;
using AutoControl.Negocio.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace AutoControl.Negocio.Servicios;

/// <summary>
/// Reglas de registro, autenticación y recuperación de cuenta.
/// Usa UserManager/SignInManager de ASP.NET Core Identity: no se implementa
/// ningún algoritmo criptográfico propio.
/// </summary>
public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _logger = logger;
    }

    // ---------------------------------------------------------------- Registro
    public async Task<Resultado> RegistrarAsync(RegistroDto datos)
    {
        var correo = datos.Correo.Trim();

        var usuario = new ApplicationUser
        {
            UserName = correo,
            Email = correo,
            NombreCompleto = datos.NombreCompleto.Trim(),
            Habilitado = true,
            FechaRegistro = DateTime.UtcNow
        };

        // CreateAsync valida correo único y política de contraseña,
        // y guarda SOLO el hash (PasswordHasher: PBKDF2 + sal + iteraciones).
        var creacion = await _userManager.CreateAsync(usuario, datos.Contrasena);
        if (!creacion.Succeeded)
        {
            return Resultado.Fallo(creacion.Errors.Select(e => e.Description).Distinct());
        }

        // Regla de negocio: todo registro público recibe SIEMPRE el rol Cliente.
        var asignacion = await _userManager.AddToRoleAsync(usuario, Roles.Cliente);
        if (!asignacion.Succeeded)
        {
            await _userManager.DeleteAsync(usuario); // no dejar usuarios sin rol
            return Resultado.Fallo("No se pudo completar el registro. Intenta nuevamente.");
        }

        _logger.LogInformation("Nuevo usuario registrado con rol {Rol}", Roles.Cliente);
        return Resultado.Ok();
    }

    // ----------------------------------------------------------- Iniciar sesión
    public async Task<ResultadoLogin> IniciarSesionAsync(string correo, string contrasena, bool recordarme)
    {
        var usuario = await _userManager.FindByEmailAsync(correo.Trim());

        // Correo inexistente o cuenta deshabilitada: mismo resultado genérico.
        if (usuario is null || !usuario.Habilitado)
        {
            return ResultadoLogin.CredencialesInvalidas;
        }

        // isPersistent = recordarme  -> cookie persistente (sobrevive al cierre del navegador)
        // lockoutOnFailure = true    -> cuenta intentos fallidos y bloquea temporalmente
        var resultado = await _signInManager.PasswordSignInAsync(
            usuario, contrasena, isPersistent: recordarme, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            return ResultadoLogin.Exitoso;
        }

        if (resultado.IsLockedOut)
        {
            _logger.LogWarning("Cuenta bloqueada temporalmente por intentos fallidos: {UserId}", usuario.Id);
            return ResultadoLogin.Bloqueado;
        }

        return ResultadoLogin.CredencialesInvalidas;
    }

    // ------------------------------------------------------------- Cerrar sesión
    public async Task CerrarSesionAsync(ClaimsPrincipal usuarioActual)
    {
        var usuario = await _userManager.GetUserAsync(usuarioActual);

        // Elimina la cookie de autenticación del navegador.
        await _signInManager.SignOutAsync();

        // Renueva el SecurityStamp: cualquier copia anterior de la cookie
        // (otra pestaña, otro equipo o una cookie robada) deja de ser válida.
        if (usuario is not null)
        {
            await _userManager.UpdateSecurityStampAsync(usuario);
        }
    }

    // ------------------------------------------------ Solicitar recuperación
    public async Task SolicitarRecuperacionAsync(string correo, Func<string, string, string> construirEnlace)
    {
        var usuario = await _userManager.FindByEmailAsync(correo.Trim());

        // Si el correo no existe o la cuenta está deshabilitada no se envía nada,
        // pero el controlador muestra el mismo mensaje: no se revela qué cuentas existen.
        if (usuario is null || !usuario.Habilitado || string.IsNullOrEmpty(usuario.Email))
        {
            _logger.LogInformation("Solicitud de recuperación para un correo no registrado o deshabilitado.");
            return;
        }

        // Token generado por Identity (DataProtectorTokenProvider):
        //  - firmado y con vencimiento (TokenLifespan configurado en Program.cs)
        //  - ligado al SecurityStamp: al cambiar la contraseña, el token deja de servir.
        var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
        var tokenCodificado = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        var enlace = construirEnlace(usuario.Id, tokenCodificado);
        var (asunto, html, texto) = PlantillasCorreo.Recuperacion(usuario.NombreCompleto, enlace);

        try
        {
            await _emailService.EnviarAsync(usuario.Email, asunto, html, texto);
            _logger.LogInformation("Correo de recuperación enviado al usuario {UserId}", usuario.Id);
        }
        catch (Exception ex)
        {
            // Nunca se registra el token ni el enlace en el log.
            _logger.LogError(ex, "Error al enviar el correo de recuperación al usuario {UserId}", usuario.Id);
        }
    }

    // ------------------------------------------------- Restablecer contraseña
    public async Task<Resultado> RestablecerContrasenaAsync(string idUsuario, string tokenCodificado, string nuevaContrasena)
    {
        const string enlaceInvalido = "El enlace de recuperación no es válido, ya venció o ya fue utilizado.";

        if (string.IsNullOrWhiteSpace(idUsuario) || string.IsNullOrWhiteSpace(tokenCodificado))
        {
            return Resultado.Fallo(enlaceInvalido);
        }

        var usuario = await _userManager.FindByIdAsync(idUsuario);
        if (usuario is null || !usuario.Habilitado)
        {
            return Resultado.Fallo(enlaceInvalido);
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(tokenCodificado));
        }
        catch (FormatException)
        {
            return Resultado.Fallo(enlaceInvalido);
        }

        // ResetPasswordAsync valida firma + vencimiento + SecurityStamp.
        // Si tiene éxito, actualiza el SecurityStamp -> el mismo token ya no puede reutilizarse.
        var resultado = await _userManager.ResetPasswordAsync(usuario, token, nuevaContrasena);
        if (!resultado.Succeeded)
        {
            return Resultado.Fallo(resultado.Errors.Select(e => e.Description).Distinct());
        }

        // Si estaba bloqueado por intentos fallidos, se desbloquea al recuperar la cuenta.
        await _userManager.SetLockoutEndDateAsync(usuario, null);
        await _userManager.ResetAccessFailedCountAsync(usuario);

        _logger.LogInformation("Contraseña restablecida para el usuario {UserId}", usuario.Id);
        return Resultado.Ok();
    }
}
