namespace TecnologiaDigitalLK.API.DTOs.Ventas
{
    public class VentaFiltroDto
    {
        public string? Busqueda { get; set; }
        public int? SucursalId { get; set; }
        public int? UsuarioId { get; set; }
        public int? MetodoPago { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public bool? Activo { get; set; }
    }
}
