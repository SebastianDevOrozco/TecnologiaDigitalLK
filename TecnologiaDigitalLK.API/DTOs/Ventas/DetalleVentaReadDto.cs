using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.DTOs.Ventas
{
    public class DetalleVentaReadDto
    {
        public string ProductoNombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string TipoTarifa { get; set; } = string.Empty; // "Detal" o "Mayor"
        public decimal CostoHistorico { get; set; }
        public decimal PrecioVendido { get; set; }
        public decimal Subtotal { get; set; }
        public decimal UtilidadNeta { get; set; }
    }
}
