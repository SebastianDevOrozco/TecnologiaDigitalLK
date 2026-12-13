using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.DTOs.Ventas
{
    public class VentaReadDto
    {
        public int Id { get; set; }
        public DateTime FechaHora { get; set; } = DateTime.UtcNow;
        public string SucursalNombre { get; set; } = string.Empty;
        public string UsuarioNombre { get; set; } = string.Empty;
        public string MetodoDePagoNombre { get; set; } = string.Empty;
        public decimal TotalVenta { get; set; }
        public decimal UtilidadNetaTotal { get; set; }
        public bool Activo { get; set; } = true;

        public ICollection<DetalleVentaReadDto> DetallesVenta { get; set; } = new List<DetalleVentaReadDto>();
    }
}
