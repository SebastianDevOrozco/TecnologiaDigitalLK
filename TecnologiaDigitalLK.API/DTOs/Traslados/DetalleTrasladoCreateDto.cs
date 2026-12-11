using System.ComponentModel.DataAnnotations;

namespace TecnologiaDigitalLK.API.DTOs.Traslados
{
    public class DetalleTrasladoCreateDto
    {
        [Required(ErrorMessage = "El producto es obligatorio.")]
        public int ProductoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0.")]
        public int Cantidad { get; set; }
    }
}
