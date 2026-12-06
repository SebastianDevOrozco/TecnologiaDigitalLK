namespace TecnologiaDigitalLK.API.DTOs.Compras
{
    public class DetalleCompraReadDto
    {
        public int Id { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public string? ProductoCodigo { get; set; }
        public int Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}
