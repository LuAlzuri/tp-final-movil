using System.ComponentModel.DataAnnotations;

namespace Turnero.App.Seguridad;

public sealed class DatosCambioContrasena
{
    [Required(ErrorMessage = "Ingresá tu contraseña actual.")]
    [StringLength(128, ErrorMessage = "La contraseña actual admite hasta 128 caracteres.")]
    public string? ContrasenaActual { get; set; }

    [Required(ErrorMessage = "Ingresá una contraseña nueva.")]
    [StringLength(128, MinimumLength = 12, ErrorMessage = "La contraseña nueva debe tener entre 12 y 128 caracteres.")]
    public string? ContrasenaNueva { get; set; }

    [Required(ErrorMessage = "Repetí la contraseña nueva.")]
    [StringLength(128, ErrorMessage = "La contraseña admite hasta 128 caracteres.")]
    [Compare(nameof(ContrasenaNueva), ErrorMessage = "Las contraseñas no coinciden.")]
    public string? RepetirContrasena { get; set; }

    public void Limpiar() => ContrasenaActual = ContrasenaNueva = RepetirContrasena = null;
}
