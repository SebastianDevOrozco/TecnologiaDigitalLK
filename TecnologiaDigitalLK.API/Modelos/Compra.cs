namespace TecnologiaDigitalLK.API.Modelos
{
    public class Compra
    {
        public int Id { get; set; }
        public DateTime FechaCompra { get; set; } = DateTime.UtcNow;
        public string? NumeroFactura { get; set; }
        public string? Proveedor { get; set; }
        public decimal TotalCompra { get; set; }
        public string? Observaciones { get; set; }
        public bool Activo { get; set; } = true;

        // Claves foráneas
        public int SucursalId { get; set; }
        public Sucursal Sucursal { get; set; } = null!;

        public int UsuarioId { get; set; }
        public Usuario Usuario { get; set; } = null!;

        // Navegación
        public ICollection<DetalleCompra> Detalles { get; set; } = new List<DetalleCompra>();
    }
}
