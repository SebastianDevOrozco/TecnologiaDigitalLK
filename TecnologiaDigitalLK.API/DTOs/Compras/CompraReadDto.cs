namespace TecnologiaDigitalLK.API.DTOs.Compras
{
    public class CompraReadDto
    {
        public int Id { get; set; }
        public DateTime FechaCompra { get; set; }
        public string? NumeroFactura { get; set; }
        public string? Proveedor { get; set; }
        public decimal TotalCompra { get; set; }
        public string? Observaciones { get; set; }
        public bool Activo { get; set; }
        public string SucursalNombre { get; set; } = string.Empty;
        public string UsuarioNombre { get; set; } = string.Empty;

        public List<DetalleCompraReadDto> Detalles { get; set; } = new();
    }
}
