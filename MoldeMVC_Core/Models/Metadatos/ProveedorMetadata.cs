//******************** Validaciones de Proveedor (clase parcial + metadata) ********************
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace MoldeMVC_Core.Models;

[ModelMetadataType(typeof(ProveedorMetadata))]
public partial class Proveedor
{
}

public class ProveedorMetadata
{
    [Required(ErrorMessage = "El nombre del proveedor es obligatorio.")]
    [StringLength(32, ErrorMessage = "Máximo 32 caracteres.")]
    public string NombreProveedor { get; set; } = null!;

    // Los proveedores solo trabajan en Quito, Guayaquil y Cuenca (combo select)
    [Required(ErrorMessage = "Seleccione la ciudad.")]
    [RegularExpression("^(Quito|Guayaquil|Cuenca)$", ErrorMessage = "La ciudad debe ser Quito, Guayaquil o Cuenca.")]
    public string Ciudad { get; set; } = null!;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
    [StringLength(256, ErrorMessage = "Máximo 256 caracteres.")]
    public string Email { get; set; } = null!;
}
//**********************************************************************************************
