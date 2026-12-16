namespace TecnologiaDigitalLK.API.DTOs.Reportes
{
    public class BalanceGeneralDto
    {
        public decimal IngresosBrutos { get; set; }       // Total vendido
        public decimal UtilidadBrutaVentas { get; set; }  // Ganancia real sobre productos vendidos
        public decimal GastosOperativos { get; set; }     // Arriendo, servicios, nómina, etc.
        public decimal BalanceNeto { get; set; }          // UtilidadBrutaVentas - GastosOperativos
        public decimal InversionCompras { get; set; }     // Dinero invertido comprando mercancía
        public int CantidadVentas { get; set; }           // Número de facturas/tickets

        // Serie día por día para la gráfica principal
        public List<ResumenDiarioDto> EvolucionDiaria { get; set; } = new();
    }
}
