//******************** Validaciones de Producto (clase parcial + metadata) ********************
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace MoldeMVC_Core.Models;

[ModelMetadataType(typeof(ProductoMetadata))]
public partial class Producto
{
}

public class ProductoMetadata
{
    [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    public string NombreProducto { get; set; } = null!;

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(200, ErrorMessage = "Máximo 200 caracteres.")]
    public string Descripcion { get; set; } = null!;

    // Formato de dinero: $ 1,250.50 (solo al mostrar; el formulario sigue igual)
    [Range(0.01, 999999, ErrorMessage = "El precio debe ser mayor a 0.")]
    [DisplayFormat(DataFormatString = "{0:$ #,##0.00}")]
    public decimal Precio { get; set; }

    // Solo el nombre del archivo que está en wwwroot/img (ej: leche.jpg)
    [Required(ErrorMessage = "Ingrese el nombre de la imagen (ej: leche.jpg).")]
    public string Imagen { get; set; } = null!;

    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; }
}
//*********************************************************************************************
