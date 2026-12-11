//******************** Validaciones de Cliente (clase parcial + metadata) ********************
// En .NET Core el atributo equivalente a [MetadataType] es [ModelMetadataType].
// Las validaciones van aquí para no tocar el modelo generado por el scaffold.
// (No se usa [Display] para que los títulos de las tablas sigan igual)
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace MoldeMVC_Core.Models;

[ModelMetadataType(typeof(ClienteMetadata))]
public partial class Cliente
{
}

public class ClienteMetadata
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    public string? Nombre { get; set; }

    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string? Direccion { get; set; }

    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    public string? Ciudad { get; set; }

    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    public string? Provincia { get; set; }

    [RegularExpression(@"^[0-9\-\s]{7,10}$", ErrorMessage = "El teléfono debe tener de 7 a 10 dígitos.")]
    public string? Telefono { get; set; }

    [RegularExpression(@"^\d{10}(\d{3})?$", ErrorMessage = "La cédula debe tener 10 dígitos (o 13 si es RUC).")]
    public string? Cedula { get; set; }

    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    public string? Pais { get; set; }

    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    public string? Foto { get; set; }
}
//********************************************************************************************
