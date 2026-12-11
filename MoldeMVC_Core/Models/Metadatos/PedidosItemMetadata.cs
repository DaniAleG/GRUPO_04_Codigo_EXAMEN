//******************** Validaciones de PedidosItem (clase parcial + metadata) ********************
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace MoldeMVC_Core.Models;

[ModelMetadataType(typeof(PedidosItemMetadata))]
public partial class PedidosItem
{
}

public class PedidosItemMetadata
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el pedido.")]
    public int PedidoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione el producto.")]
    public int ProductoId { get; set; }

    [Range(1, 1000, ErrorMessage = "La cantidad debe estar entre 1 y 1000.")]
    public int Cantidad { get; set; }
}
//************************************************************************************************
