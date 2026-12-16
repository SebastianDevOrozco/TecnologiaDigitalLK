namespace TecnologiaDigitalLK.API.DTOs.Reportes
{
    public class ReporteFinancieroFiltroDto
    {
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public int? SucursalId { get; set; } // null = Todas las sucursales juntas
        public int? MetodoPagoId { get; set; } // null = Todos los métodos
    }
}

