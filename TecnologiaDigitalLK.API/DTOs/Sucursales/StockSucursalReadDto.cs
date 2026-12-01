namespace TecnologiaDigitalLK.API.DTOs.Sucursales
{
    public class StockSucursalReadDto
    {
        public int SucursalId { get; set; }
        public string SucursalNombre { get; set; } = string.Empty;
        public int CantidadActual { get; set; }
    }
}
