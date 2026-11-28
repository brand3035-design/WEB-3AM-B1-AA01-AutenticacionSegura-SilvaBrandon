using AutoControl.Datos;
using AutoControl.Datos.Entidades;
using AutoControl.Datos.Inicializacion;
using AutoControl.Infraestructura;
using AutoControl.Negocio;
using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.WebEncoders;
using System.Text.Encodings.Web;
using System.Text.Unicode;

var builder = WebApplication.CreateBuilder(args);

// =====================================================================
// 1. CAPAS (inyección de dependencias)
// =====================================================================
var cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:DefaultConnection.");

builder.Services.AgregarCapaDatos(cadenaConexion);                       // Datos
builder.Services.AgregarCapaNegocio();                                   // Negocio
builder.Services.AgregarInfraestructuraCorreo(builder.Configuration);    // Correo SMTP

// =====================================================================
// 2. ASP.NET CORE IDENTITY (usuarios, roles, hash y tokens)
// =====================================================================
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(opciones =>
    {
        // Usuario: el correo es el nombre de usuario y debe ser único.
        opciones.User.RequireUniqueEmail = true;
        opciones.SignIn.RequireConfirmedAccount = false;

        // Política de contraseña
        opciones.Password.RequiredLength = OpcionesSeguridad.LongitudMinimaContrasena;
        opciones.Password.RequireDigit = true;
        opciones.Password.RequireLowercase = true;
        opciones.Password.RequireUppercase = true;
        opciones.Password.RequireNonAlphanumeric = true;
        opciones.Password.RequiredUniqueChars = 4;

        // Bloqueo temporal por intentos fallidos
        opciones.Lockout.AllowedForNewUsers = true;
        opciones.Lockout.MaxFailedAccessAttempts = OpcionesSeguridad.IntentosFallidosPermitidos;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(OpcionesSeguridad.MinutosBloqueo);
    })
    .UsarPersistenciaSqlServer()              // EF Core + SQL Server (capa de Datos)
    .AddDefaultTokenProviders()               // tokens de recuperación de contraseña
    .AddErrorDescriber<ErroresIdentityEspanol>();

// Hash de contraseñas: PasswordHasher de Identity (formato V3 = PBKDF2-HMAC-SHA512
// con sal aleatoria de 128 bits). Se fija el número de iteraciones explícitamente.
builder.Services.Configure<PasswordHasherOptions>(opciones =>
{
    opciones.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
    opciones.IterationCount = OpcionesSeguridad.IteracionesPbkdf2;
});

// Vencimiento del token de "Olvidé mi contraseña".
builder.Services.Configure<DataProtectionTokenProviderOptions>(opciones =>
    opciones.TokenLifespan = TimeSpan.FromMinutes(OpcionesSeguridad.MinutosVigenciaTokenRecuperacion));

// Revalida la cookie contra la base en cada petición: si el admin cambia el rol
// o deshabilita la cuenta, el cambio se aplica de inmediato.
// (En producción con mucho tráfico se usaría un intervalo de algunos minutos.)
builder.Services.Configure<SecurityStampValidatorOptions>(opciones =>
    opciones.ValidationInterval = TimeSpan.Zero);

// =====================================================================
// 3. COOKIE DE AUTENTICACIÓN
// =====================================================================
builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.Cookie.Name = "AutoControl.Auth";
    opciones.Cookie.HttpOnly = true;                              // JavaScript no puede leerla
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;     // solo viaja por HTTPS
    opciones.Cookie.SameSite = SameSiteMode.Lax;                  // mitiga CSRF entre sitios

    opciones.LoginPath = "/Cuenta/Login";
    opciones.LogoutPath = "/Cuenta/Logout";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";

    // Vigencia con "Recordarme" (cookie PERSISTENTE, tiene fecha Expires).
    opciones.ExpireTimeSpan = TimeSpan.FromDays(OpcionesSeguridad.DiasRecordarme);
    opciones.SlidingExpiration = true;

    // Sin "Recordarme": cookie de SESIÓN (sin Expires, el navegador la borra al cerrarse)
    // y además el ticket caduca en el servidor tras 30 min de inactividad.
    opciones.Events.OnSigningIn = contexto =>
    {
        if (!contexto.Properties.IsPersistent)
        {
            var emitida = contexto.Properties.IssuedUtc ?? DateTimeOffset.UtcNow;
            contexto.Properties.ExpiresUtc = emitida.AddMinutes(OpcionesSeguridad.MinutosSesionNormal);
        }
        return Task.CompletedTask;
    };
});

// =====================================================================
// 4. MVC + ANTIFORGERY
// =====================================================================
builder.Services.AddAntiforgery(opciones =>
{
    opciones.Cookie.Name = "AutoControl.Antiforgery";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddControllersWithViews(opciones =>
{
    // Valida el token antiforgery en TODOS los POST/PUT/DELETE automáticamente.
    opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// Las vistas muestran tildes y ñ sin convertirlas a entidades (&#xF3;).
// Sigue codificando < > & " ' para prevenir XSS.
builder.Services.Configure<WebEncoderOptions>(opciones =>
    opciones.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// =====================================================================
// 5. INICIALIZACIÓN: migraciones + roles + administrador inicial
// =====================================================================
await InicializadorBaseDatos.InicializarAsync(app.Services);

// =====================================================================
// 6. PIPELINE HTTP
// =====================================================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();   // ¿quién es? (lee la cookie)
app.UseAuthorization();    // ¿tiene permiso? ([Authorize] y roles)

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
