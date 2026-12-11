namespace TecnologiaDigitalLK.API.DTOs.Traslados
{
    public class TrasladoFiltroDto
    {
        public string? Busqueda { get; set; }
        public int? SucursalOrigenId { get; set; }
        public int? SucursalDestinoId { get; set; }
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
    }
}
