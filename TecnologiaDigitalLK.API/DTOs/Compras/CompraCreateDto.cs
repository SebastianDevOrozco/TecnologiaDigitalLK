using System.ComponentModel.DataAnnotations;

namespace TecnologiaDigitalLK.API.DTOs.Compras
{
    public class CompraCreateDto
    {
        [MaxLength(50, ErrorMessage = "El número de factura no puede superar los 50 caracteres.")]
        public string? NumeroFactura { get; set; }

        [MaxLength(150, ErrorMessage = "El nombre del proveedor no puede superar los 150 caracteres.")]
        public string? Proveedor { get; set; }

        [MaxLength(500, ErrorMessage = "Las observaciones no pueden superar los 500 caracteres.")]
        public string? Observaciones { get; set; }

        [Required(ErrorMessage = "La sucursal de destino es obligatoria.")]
        public int SucursalId { get; set; }

        [Required(ErrorMessage = "Debe incluir al menos un producto en la compra.")]
        [MinLength(1, ErrorMessage = "La compra debe tener al menos un detalle.")]
        public List<DetalleCompraCreateDto> Detalles { get; set; } = new();
    }
}
