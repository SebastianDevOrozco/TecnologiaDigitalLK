using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.DTOs.Traslados
{
    public class DetalleTrasladoReadDto
    {
        public int Id { get; set; }
        public int TrasladoId { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
    }
}
