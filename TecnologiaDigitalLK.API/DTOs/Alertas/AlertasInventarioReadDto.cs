namespace TecnologiaDigitalLK.API.DTOs.Alertas
{
    public class AlertasInventarioReadDto
    {
        public int SucursalId { get; set; }
        public int DiasEvaluadosBajaRotacion { get; set; }
        public int TotalStockCritico { get; set; }
        public int TotalBajaRotacion { get; set; }

        public List<ProductoStockCriticoDto> StockCritico { get; set; } = new();
        public List<ProductoBajaRotacionDto> BajaRotacion { get; set; } = new();
    }
}
