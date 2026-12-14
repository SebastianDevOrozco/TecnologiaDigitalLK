using System.ComponentModel.DataAnnotations;

namespace TecnologiaDigitalLK.API.DTOs.Gastos
{
    public class GastoCreateDto
    {
        [Required]
        [MaxLength(250)]
        public string Descripcion { get; set; } = string.Empty;

        [Required]
        [Range(1, double.MaxValue, ErrorMessage = "El monto del gasto debe ser mayor a 0.")]
        public decimal Monto { get; set; }
    }
}
