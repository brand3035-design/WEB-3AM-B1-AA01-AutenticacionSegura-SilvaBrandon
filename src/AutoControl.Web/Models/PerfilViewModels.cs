using System.ComponentModel.DataAnnotations;
using AutoControl.Negocio.Comun;
using AutoControl.Negocio.Modelos;

namespace AutoControl.Web.Models;

public class PerfilViewModel
{
    public PerfilDto Perfil { get; set; } = default!;
    public EditarNombreViewModel EditarNombre { get; set; } = new();
}

public class EditarNombreViewModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 100 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;
}

public class CambiarContrasenaViewModel
{
    [Required(ErrorMessage = "Ingresa tu contraseña actual.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string ContrasenaActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = OpcionesSeguridad.LongitudMinimaContrasena,
        ErrorMessage = "La contraseña debe tener al menos {2} caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}

public class AdminUsuariosViewModel
{
    public IReadOnlyList<UsuarioListadoDto> Usuarios { get; set; } = Array.Empty<UsuarioListadoDto>();
    public string IdUsuarioActual { get; set; } = string.Empty;
}
