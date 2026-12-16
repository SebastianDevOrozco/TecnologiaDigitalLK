namespace TecnologiaDigitalLK.API.DTOs.Reportes
{
    public class ResumenDiarioDto
    {
        public DateTime Fecha { get; set; }
        public decimal Ingresos { get; set; }
        public decimal Utilidad { get; set; }
        public decimal Gastos { get; set; }
    }
}
