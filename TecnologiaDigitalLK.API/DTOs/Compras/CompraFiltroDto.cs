namespace TecnologiaDigitalLK.API.DTOs.Compras
{
    public class CompraFiltroDto
    {
        public string? Busqueda { get; set; } // Filtra por NumeroFactura o Proveedor
        public int? SucursalId { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public bool? Activo { get; set; }
    }
}
