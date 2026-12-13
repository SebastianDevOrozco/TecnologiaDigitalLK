using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TecnologiaDigitalLK.API.DTOs.Ventas
{
    public class DetalleVentaCreateDto
    {
        [Required(ErrorMessage = "El ID del producto es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El ID del producto debe ser mayor a 0.")]
        public int ProductoId { get; set; }

        [Required(ErrorMessage = "La cantidad es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser al menos 1.")]
        public int Cantidad { get; set; }

        [Required(ErrorMessage = "El tipo de tarifa es obligatorio.")]
        [MaxLength(20, ErrorMessage = "El tipo de tarifa no puede superar los 20 caracteres.")]
        [RegularExpression("^(Detal|Mayor)$", ErrorMessage = "El tipo de tarifa debe ser 'Detal' o 'Mayor'.")]
        public string TipoTarifa { get; set; } = string.Empty; // "Detal" o "Mayor"

        [Required(ErrorMessage = "El precio vendido es obligatorio.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El precio vendido debe ser mayor a 0.")]
        public decimal PrecioVendido { get; set; }
    }
}
