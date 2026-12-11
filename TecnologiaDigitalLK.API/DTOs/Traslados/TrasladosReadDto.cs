using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.DTOs.Traslados
{
    public class TrasladosReadDto
    {
        public int Id { get; set; }
        public DateTime FechaHora { get; set; } = DateTime.UtcNow;

        public string SucursalOrigenNombre { get; set; } = string.Empty;

        public string SucursalDestinoNombre { get; set; } = string.Empty;

        public string UsuarioNombre { get; set; } = string.Empty;

        public string? Observacion { get; set; }

        public ICollection<DetalleTrasladoReadDto> DetallesTraslado { get; set; } = new List<DetalleTrasladoReadDto>();
    }
}
