//******************** Validaciones de Pedido (clase parcial + metadata) ********************
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace MoldeMVC_Core.Models;

[ModelMetadataType(typeof(PedidoMetadata))]
public partial class Pedido
{
}

public class PedidoMetadata
{
    [Required(ErrorMessage = "Seleccione el cliente.")]
    public int? ClienteId { get; set; }

    // Formato de fecha: 10/12/2026 (solo al mostrar)
    [Required(ErrorMessage = "La fecha del pedido es obligatoria.")]
    [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}")]
    public DateTime? FechaPedido { get; set; }
}
//*******************************************************************************************
