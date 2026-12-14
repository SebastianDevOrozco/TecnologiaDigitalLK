namespace TecnologiaDigitalLK.API.DTOs.Gastos
{
    public class GastoReadDto
    {
        public int Id { get; set; }
        public DateTime FechaHora { get; set; }
        public string SucursalNombre { get; set; } = string.Empty;
        public string UsuarioNombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public bool Activo { get; set; }
    }
}
