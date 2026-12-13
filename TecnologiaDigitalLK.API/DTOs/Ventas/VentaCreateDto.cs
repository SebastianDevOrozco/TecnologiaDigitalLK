using System.ComponentModel.DataAnnotations;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.DTOs.Ventas
{
    public class VentaCreateDto
    {
        [Required(ErrorMessage = "El metodo de pago es obligatorio.")]
        public int MetodoPagoId { get; set; }

        [Required(ErrorMessage = "Debe incluir al menos un producto en la venta.")]
        [MinLength(1, ErrorMessage = "La venta debe tener al menos un detalle.")]
        public ICollection<DetalleVentaCreateDto> DetallesVenta { get; set; } = new List<DetalleVentaCreateDto>();
    }
}
