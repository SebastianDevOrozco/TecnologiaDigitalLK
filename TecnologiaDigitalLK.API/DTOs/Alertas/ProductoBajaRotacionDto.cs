namespace TecnologiaDigitalLK.API.DTOs.Alertas
{
    public class ProductoBajaRotacionDto
    {
        public int ProductoId { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public string CategoriaNombre { get; set; } = string.Empty;
        public int CantidadActual { get; set; }
        public decimal CapitalInmovilizado { get; set; } // CantidadActual * CostoAdquisicion (útil para reposición)
        public DateTime? UltimaFechaVenta { get; set; }
        public int? DiasSinVender { get; set; }
    }
}
