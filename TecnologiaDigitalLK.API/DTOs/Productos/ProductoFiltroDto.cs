namespace TecnologiaDigitalLK.API.DTOs.Productos
{
    public class ProductoFiltroDto
    {
        public string? Busqueda { get; set; }
        public int? CategoriaId { get; set; }
        public int? SucursalId { get; set; }
        public bool? SoloConStock { get; set; }
        public bool? Activo { get; set; }
    }
}
