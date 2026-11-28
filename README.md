# AA01 · Módulo integral de autenticación y seguridad — AutoControl 360

**Programación Web I · Instituto Superior Tecnológico Cordillera**
Estudiante: **Brandon Silva** · Paralelo **3AM** · Actividad Autónoma 1 (B1)

Módulo de identidad para el sistema web de un taller de mantenimiento automotriz: registro, inicio y cierre de sesión con cookies seguras, recuperación de cuenta con **correo electrónico real**, gestión de perfil y autorización por roles (**Cliente** y **Administrador**). Es una evolución independiente del login demostrativo de AD01; no incluye la página institucional ni el CRUD de mantenimientos.

---

## 1. Tecnologías

| Componente | Tecnología |
|---|---|
| Presentación | ASP.NET Core MVC (**.NET 10**), Razor, Bootstrap 5 (local en `wwwroot/lib`) |
| Negocio | Servicios C# (`IAuthService`, `IPerfilService`, `IAdminUsuariosService`) |
| Datos | **SQL Server 2022**, **Entity Framework Core 10**, migraciones |
| Seguridad | ASP.NET Core Identity: `PasswordHasher` (PBKDF2), cookies, tokens, `[Authorize]` y roles |
| Correo | `IEmailService` implementado con **MailKit 4** sobre SMTP (Gmail con contraseña de aplicación) |

## 2. Arquitectura de tres capas

```
AutenticacionSegura.sln
├── database/AutenticacionSegura.sql   Script SQL de preparación de la base
├── docs/                              Plantilla de secretos (sin valores reales)
└── src/
    ├── AutoControl.Web              ← PRESENTACIÓN (MVC)
    │   ├── Controllers/             Cuenta, Perfil, AreaPersonal, Admin, Home (controladores delgados)
    │   ├── Models/                  ViewModels con validaciones (DataAnnotations)
    │   ├── Views/                   Vistas Razor
    │   └── Program.cs               Configuración: Identity, cookies, antiforgery, inyección de dependencias
    │
    ├── AutoControl.Negocio          ← NEGOCIO
    │   ├── Interfaces/              IAuthService, IPerfilService, IAdminUsuariosService, IEmailService
    │   ├── Servicios/               AuthService, PerfilService, AdminUsuariosService, PlantillasCorreo
    │   ├── Seguridad/               ErroresIdentityEspanol (mensajes de Identity en español)
    │   └── Comun/                   Resultado, OpcionesSeguridad (valores de la política)
    │
    ├── AutoControl.Datos            ← DATOS
    │   ├── Entidades/ApplicationUser.cs
    │   ├── AppDbContext.cs          IdentityDbContext<ApplicationUser>
    │   ├── Migrations/              Migración 20261127140730_InicialIdentidad + snapshot
    │   └── Inicializacion/          Seeding: roles + administrador inicial
    │
    └── AutoControl.Infraestructura  ← INFRAESTRUCTURA DE CORREO
        └── Correo/SmtpEmailService.cs   Implementación real de IEmailService (MailKit)
```

**Dependencias:** `Web → Negocio → Datos` · `Infraestructura → Negocio` · `Web` referencia `Datos` e `Infraestructura` solo para registrarlos en el contenedor de dependencias.

**Regla aplicada:** los controladores no contienen reglas de negocio ni consultas a la base. Por ejemplo, `CuentaController.Registro` solo valida el `ModelState` y llama a `IAuthService.RegistrarAsync`; la regla "todo registro recibe el rol Cliente" está en `AuthService`. La capa de negocio solo *solicita* el envío del correo mediante `IEmailService`; no conoce SMTP.

## 3. Requisitos previos

- **Visual Studio 2026** con la carga de trabajo *ASP.NET y desarrollo web* (incluye el SDK de **.NET 10**).
- **SQL Server 2022** (instancia usada en desarrollo: `localhost\SQL2022`) y SQL Server Management Studio. También funciona con SQL Server Express o LocalDB cambiando la cadena de conexión.
- Una cuenta de **Gmail** con verificación en 2 pasos activada, para crear una contraseña de aplicación.

## 4. Instalación y ejecución

### 4.1 Clonar
```bash
git clone https://github.com/brand3035-design/WEB-3AM-B1-AA01-AutenticacionSegura-SilvaBrandon.git
```
Abra `AutenticacionSegura.sln` con Visual Studio. Si aparece el aviso *"Este proyecto se descargó de la Web"*, elija **Confiar y continuar**.

### 4.2 Crear la contraseña de aplicación de Gmail
1. En <https://myaccount.google.com/security> active la **Verificación en 2 pasos**.
2. Abra <https://myaccount.google.com/apppasswords>, escriba un nombre (por ejemplo `AutoControl AA01`), pulse **Crear** y copie los 16 caracteres **sin espacios**.

> La contraseña normal de Gmail **no funciona** por SMTP; se necesita la contraseña de aplicación.

### 4.3 Configurar los secretos (User Secrets, fuera del repositorio)

Clic derecho en `AutoControl.Web` → **Administrar secretos de usuario** y pegue, con sus propios valores:
```json
{
  "Smtp:Usuario": "su-correo@gmail.com",
  "Smtp:Contrasena": "contraseña-de-aplicacion-16-letras",
  "Smtp:CorreoRemitente": "su-correo@gmail.com",
  "AdminInicial:Correo": "admin@autocontrol.test",
  "AdminInicial:Contrasena": "Admin#2026Seguro"
}
```
También se pueden configurar por consola, desde `src/AutoControl.Web`:
```bash
dotnet user-secrets set "Smtp:Usuario" "su-correo@gmail.com"
dotnet user-secrets set "Smtp:Contrasena" "xxxxxxxxxxxxxxxx"
dotnet user-secrets set "Smtp:CorreoRemitente" "su-correo@gmail.com"
dotnet user-secrets set "AdminInicial:Correo" "admin@autocontrol.test"
dotnet user-secrets set "AdminInicial:Contrasena" "Admin#2026Seguro"
```
Los secretos se guardan en `%APPDATA%\Microsoft\UserSecrets\aa01-autenticacion-segura-autocontrol360\secrets.json`, **no** dentro del proyecto. `appsettings.json` solo contiene valores vacíos. En un servidor se usan variables de entorno con doble guion bajo, por ejemplo `Smtp__Contrasena`.

### 4.4 Base de datos

Cadena de conexión en `src/AutoControl.Web/appsettings.json`:
```
Server=localhost\SQL2022;Database=AutoControlAuthDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```
Ajuste `Server=` a su instancia: `.\SQLEXPRESS` para SQL Server Express o `(localdb)\MSSQLLocalDB` para LocalDB. Luego elija **una** opción:

- **A. Automática (recomendada):** al ejecutar la app, `InicializadorBaseDatos` aplica la migración y crea la base, las tablas, los roles y el administrador inicial.
- **B. Consola del Administrador de paquetes** (proyecto predeterminado `AutoControl.Datos`):
  ```powershell
  Update-Database -Project AutoControl.Datos -StartupProject AutoControl.Web
  ```
- **C. Script SQL:** ejecute `database/AutenticacionSegura.sql` en SSMS. Crea la base, las tablas de Identity y los roles. Es idempotente y fue generado con:
  ```powershell
  Script-Migration -Idempotent -Project AutoControl.Datos -StartupProject AutoControl.Web -Output database\AutenticacionSegura.sql
  ```

### 4.5 Ejecutar
1. Clic derecho en **AutoControl.Web** → **Establecer como proyecto de inicio**.
2. Presione **F5** con el perfil **https**. Si Visual Studio pide confiar en el certificado de desarrollo, acepte.
3. La aplicación abre en `https://localhost:7180`.

## 5. Usuarios ficticios de prueba

| Rol | Correo | Contraseña | Cómo se crea |
|---|---|---|---|
| Administrador | `admin@autocontrol.test` | La definida en `AdminInicial:Contrasena` (ejemplo local: `Admin#2026Seguro`) | Seeding al iniciar la app |
| Cliente | `su-correo+cliente@gmail.com` | `Cliente#2026` | Formulario **Crear cuenta** |

> Para probar la recuperación, el cliente debe registrarse con un **buzón real**. Gmail entrega los correos con `+alias` en la misma bandeja (`correo+cliente@gmail.com` llega a `correo@gmail.com`), así se pueden crear varios usuarios con un solo buzón. Estas credenciales solo existen en la base local de desarrollo.

## 6. Cómo se cumple cada requisito de seguridad

| Requisito | Implementación | Dónde |
|---|---|---|
| Hash seguro de contraseñas | `PasswordHasher` de Identity, formato V3: **PBKDF2-HMAC-SHA512**, sal aleatoria de 128 bits, **210 000 iteraciones**. No se guarda texto legible, cifrado reversible ni SHA-256 directo. El hash almacenado empieza con `AQAAAAIAAzRQ`, que codifica versión V3, HMAC-SHA512 y 210 000 iteraciones | `Program.cs` (`PasswordHasherOptions`) |
| Correo único | `User.RequireUniqueEmail = true` + índice único `UserNameIndex` (el correo es el UserName) | `Program.cs`, migración |
| Política de contraseña | Mínimo 8 caracteres, mayúscula, minúscula, número, símbolo y 4 caracteres distintos | `Program.cs` |
| Validación en servidor | DataAnnotations + `ModelState.IsValid` en cada POST + validaciones de Identity | `Models/`, controladores |
| Antiforgery | `AutoValidateAntiforgeryTokenAttribute` global; los formularios incluyen el token automáticamente. El logout también es POST | `Program.cs`, `_Layout.cshtml` |
| Bloqueo temporal | 5 intentos fallidos → bloqueo de 5 minutos (`lockoutOnFailure: true`) | `Program.cs`, `AuthService` |
| Mensajes genéricos | El login muestra el mismo mensaje si el correo no existe, si la contraseña falla o si la cuenta está bloqueada o deshabilitada. "Olvidé mi contraseña" responde igual exista o no la cuenta | `CuentaController`, `AuthService` |
| Cookie segura | `HttpOnly`, `Secure` (solo HTTPS), `SameSite=Lax`, nombre `AutoControl.Auth` | `Program.cs` |
| Recordarme | Ver sección 7 | `Program.cs` |
| Token de recuperación | `GeneratePasswordResetTokenAsync` (firmado con Data Protection), **vence a los 30 minutos** y está ligado al `SecurityStamp`: al usarse correctamente el stamp cambia y el token **queda invalidado** | `AuthService`, `Program.cs` |
| Correo real | MailKit se conecta a `smtp.gmail.com:587` con STARTTLS, se autentica y entrega el mensaje al buzón. No existe modo simulado | `SmtpEmailService` |
| Logout que invalida | Borra la cookie y renueva el `SecurityStamp`: una copia previa de la cookie deja de funcionar | `AuthService.CerrarSesionAsync` |
| Autorización en servidor | `[Authorize]` en Perfil y AreaPersonal; `[Authorize(Roles = "Administrador")]` en Admin → **403 Acceso denegado**. Ocultar el menú es solo visual | Controladores |
| Sin autoasignación de privilegios | El registro no tiene campo de rol (se ignora aunque se inyecte); solo el Administrador puede llamar a `CambiarRol` | `RegistroViewModel`, `AuthService`, `AdminController` |
| Último administrador | No se puede quitar el rol ni deshabilitar al último administrador activo; un administrador no puede deshabilitarse a sí mismo | `AdminUsuariosService` |
| Cambios aplicados al instante | `SecurityStampValidator` revalida la cookie en cada petición (`ValidationInterval = 0`): un cambio de rol o una cuenta deshabilitada se aplica en la siguiente petición | `Program.cs` |
| Secretos fuera del repositorio | User Secrets / variables de entorno; `.gitignore` excluye `secrets.json`, `.env` y `appsettings.Production.json` | `.gitignore`, sección 4.3 |
| Dependencias sin vulnerabilidades conocidas | Versiones flotantes `10.0.*` (paquetes Microsoft) y `4.*` (MailKit) para recibir los parches de seguridad de cada versión | Archivos `.csproj` |

## 7. Cookies: sesión vs. persistente

| Inicio de sesión | Tipo de cookie | Comportamiento |
|---|---|---|
| **Sin** "Recordarme" | **Cookie de sesión** (en DevTools, *Vencimiento: Sesión*) | El navegador la elimina al cerrarse. Además el ticket caduca en el servidor tras **30 minutos de inactividad** (expiración deslizante) |
| **Con** "Recordarme" | **Cookie persistente** (*Vencimiento*: fecha a +7 días) | Sobrevive al cierre del navegador hasta 7 días y se renueva con el uso |

- **Actualizar u otra pestaña:** todas las pestañas del mismo perfil comparten las cookies, por eso la sesión se mantiene.
- **Incógnito:** usa un almacén de cookies separado y vacío; no hereda la sesión normal y obliga a iniciar sesión.
- **Cerrar el navegador:** Chrome y Edge con *"Continuar donde lo dejaste"* pueden restaurar cookies de sesión al reabrir. Es una función del navegador, no de la aplicación; para probar la cookie de sesión hay que desactivar esa opción.
- **Logout:** elimina la cookie `AutoControl.Auth` (verificado en DevTools → Aplicación → Cookies) y renueva el `SecurityStamp`, así que ni una cookie persistente copiada sigue siendo válida.

## 8. Desarrollo local vs. despliegue público

- En desarrollo, el enlace del correo se genera con el host actual, por ejemplo `https://localhost:7180/Cuenta/Restablecer?uid=...&token=...`. **Un enlace `localhost` solo funciona en el equipo donde corre la aplicación**: si el correo se abre en el celular, el enlace no carga. Para las pruebas, el correo se abre en el mismo computador.
- En un despliegue público (Azure App Service, IIS, etc.):
  - Configurar `App__UrlPublica=https://su-dominio.com` para que los enlaces apunten al dominio real.
  - Definir `Smtp__*`, `AdminInicial__*` y la cadena de conexión como **variables de entorno** o en un almacén de secretos (Azure Key Vault), nunca en el repositorio.
  - Usar un certificado HTTPS válido (las cookies son `Secure`), un SQL Server administrado y, preferiblemente, un proveedor de correo transaccional (SendGrid, Brevo) en lugar de Gmail.
  - Con varios servidores, compartir las claves de Data Protection, que firman cookies y tokens.

## 9. Casos de prueba (ejecutados y verificados)

| N.º | Prueba | Cómo se ejecutó | Resultado obtenido |
|---|---|---|---|
| 1 | Registrar Cliente válido | Crear cuenta con datos válidos | ✅ Usuario creado en `AspNetUsers` con rol Cliente |
| 2 | Correo duplicado o contraseña inválida | Mismo correo otra vez; contraseña sin mayúscula, número ni símbolo | ✅ "Ya existe una cuenta…" y mensajes de la política |
| 3 | Login válido y logout | Entrar → Área personal → Cerrar sesión → abrir `/AreaPersonal` | ✅ Redirige al login |
| 4 | Contraseña incorrecta repetida | 5 intentos fallidos y luego la correcta | ✅ Mensaje genérico; cuenta marcada "Bloqueada" en el panel de administración |
| 5 | Recuperación por correo real | "¿Olvidaste tu contraseña?" | ✅ Mensaje recibido en Gmail con enlace que vence en 30 minutos |
| 6 | Restablecer con token válido | Abrir el enlace, crear nueva contraseña e iniciar sesión | ✅ Inicio de sesión con la nueva contraseña |
| 7 | Token inválido, vencido o reutilizado | Reabrir el mismo enlace ya usado | ✅ "El enlace… no es válido, ya venció o ya fue utilizado" |
| 8 | Cliente entra a URL administrativa | Como Cliente, abrir `https://localhost:7180/Admin` | ✅ **Acceso denegado (HTTP 403)** |
| 9 | Administrador cambia rol o estado | Cambiar el rol del cliente y deshabilitar/habilitar su cuenta | ✅ Se aplica en la siguiente petición; deshabilitado no puede entrar |
| 10 | Cliente intenta asignarse Administrador | El Cliente no puede acceder a `/Admin` ni a sus acciones POST | ✅ Rechazado por el servidor (403) |
| 11 | Cambio con contraseña actual errónea | Perfil → Cambiar contraseña con la actual incorrecta | ✅ "La contraseña actual es incorrecta"; no se modifica |
| 12 | Actualizar página y abrir otra pestaña | F5 y nueva pestaña en `localhost:7180` | ✅ Se conserva la autenticación |
| 13 | Ventana de incógnito | Abrir `/AreaPersonal` en incógnito | ✅ Pide iniciar sesión |
| 14 | "Recordarme" y cerrar sesión | DevTools → Aplicación → Cookies | ✅ Sin Recordarme: *Sesión*; con Recordarme: fecha a 7 días; HttpOnly, Secure, SameSite=Lax; tras logout la cookie desaparece |

**Evidencia del correo real:** en las capturas se oculta el token del enlace y los datos personales.

## 10. Uso de IA y fuentes

El registro de herramientas de IA, prompts, finalidad, correcciones y verificaciones propias se entrega en un PDF aparte por el formulario institucional.

Documentación oficial consultada:
- Introducción a Identity en ASP.NET Core — <https://learn.microsoft.com/aspnet/core/security/authentication/identity>
- Configuración de Identity (contraseñas, bloqueo, cookies) — <https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration>
- Confirmación de cuenta y recuperación de contraseña — <https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm>
- Autorización basada en roles — <https://learn.microsoft.com/aspnet/core/security/authorization/roles>
- Prevención de ataques XSRF/CSRF (antiforgery) — <https://learn.microsoft.com/aspnet/core/security/anti-request-forgery>
- Almacenamiento seguro de secretos (User Secrets) — <https://learn.microsoft.com/aspnet/core/security/app-secrets>
- Migraciones de EF Core — <https://learn.microsoft.com/ef/core/managing-schemas/migrations/>
- MailKit — <https://github.com/jstedfast/MailKit>
- Contraseñas de aplicación de Google — <https://support.google.com/accounts/answer/185833>
- OWASP Password Storage Cheat Sheet — <https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html>
- OWASP Authentication Cheat Sheet — <https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html>