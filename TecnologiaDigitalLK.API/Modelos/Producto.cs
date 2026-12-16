using System.Security.Cryptography;

namespace TecnologiaDigitalLK.API.Modelos
{
    public class Producto
    {
        public int Id { get; set; }
        public int CategoriaId { get; set; }
        public Categoria? Categoria { get; set; }

        public string Codigo { get; set; }  = RandomNumberGenerator.GetHexString(6).ToUpper();
        public string Nombre { get; set; } = string.Empty;
        public string? ImagenRuta { get; set; }
        public string? ImagenPublicId { get; set; }

        public decimal CostoAdquisicion { get; set; }
        public decimal PrecioDetal { get; set; }
        public decimal PrecioMayor { get; set; }
        public int StockMinimo { get; set; }
        public bool Activo { get; set; } = true;

        public ICollection<StockSucursal> StocksSucursal { get; set; } = new List<StockSucursal>();
        public ICollection<DetalleVenta> DetallesVenta { get; set; } = new List<DetalleVenta>();
        public ICollection<DetalleTraslado> DetallesTraslado { get; set; } = new List<DetalleTraslado>();
        public ICollection<DetalleCompra> DetallesCompra { get; set; } = new List<DetalleCompra>();
    }
}
