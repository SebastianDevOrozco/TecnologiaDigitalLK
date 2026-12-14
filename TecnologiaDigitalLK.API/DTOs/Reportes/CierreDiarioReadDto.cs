namespace TecnologiaDigitalLK.API.DTOs.CierreCaja
{
    public class CierreDiarioReadDto
    {
        public DateTime FechaConsultada { get; set; }
        public int SucursalId { get; set; }
        public string SucursalNombre { get; set; } = string.Empty;

        // Totales generales del día
        public int CantidadVentas { get; set; }
        public decimal TotalIngresos { get; set; }
        public int CantidadGastos { get; set; }
        public decimal TotalGastos { get; set; }

        // Arqueo físico de caja (solo movimientos en Efectivo)
        public decimal IngresosEnEfectivo { get; set; }
        public decimal EfectivoEsperadoEnCaja { get; set; }

        // Desglose por medio de pago (Efectivo, Nequi, Tarjeta, Transferencia, etc.)
        public List<DesgloseMetodoDePagoDto> DesgloseIngresosPorMetodoPago { get; set; } = new();
    }
}
