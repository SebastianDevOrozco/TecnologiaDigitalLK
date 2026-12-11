using System.ComponentModel.DataAnnotations;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.DTOs.Traslados
{
    public class TrasladosCreateDto
    {
        [Required(ErrorMessage = "La Sucursal de origen es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debes seleccionar una sucursal válida.")]
        public int SucursalOrigenId { get; set; }

        [Required(ErrorMessage = "La Sucursal de destino es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debes seleccionar una sucursal válida.")]
        public int SucursalDestinoId { get; set; }
        public string? Observacion { get; set; }

        [Required(ErrorMessage = "Debe incluir al menos un producto en el traslado.")]
        [MinLength(1, ErrorMessage = "La compra debe tener al menos un detalle.")]
        public ICollection<DetalleTrasladoCreateDto> Detalles { get; set; } = new List<DetalleTrasladoCreateDto>();
    }
}
