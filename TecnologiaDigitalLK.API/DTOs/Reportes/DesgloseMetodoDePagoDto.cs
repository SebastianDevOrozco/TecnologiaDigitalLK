namespace TecnologiaDigitalLK.API.DTOs.CierreCaja
{
    public class DesgloseMetodoDePagoDto
    {
        public int MetodoPagoId { get; set; }
        public string MetodoPagoNombre { get; set; } = string.Empty;
        public decimal TotalIngresos { get; set; }
    }
}
