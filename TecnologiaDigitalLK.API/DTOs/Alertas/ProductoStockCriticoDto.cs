namespace TecnologiaDigitalLK.API.DTOs.Alertas
{
    public class ProductoStockCriticoDto
    {
        public int ProductoId { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public string CategoriaNombre { get; set; } = string.Empty;
        public int CantidadActual { get; set; }
        public int StockMinimo { get; set; }
        public int UnidadesFaltantes => Math.Max(0, StockMinimo - CantidadActual);
    }
}
