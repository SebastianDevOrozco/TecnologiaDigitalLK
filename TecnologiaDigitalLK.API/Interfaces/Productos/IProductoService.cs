using TecnologiaDigitalLK.API.DTOs.Productos;

namespace TecnologiaDigitalLK.API.Interfaces.Productos
{
    public interface IProductoService
    {
        Task<ProductoReadDto> CrearProductoAsync(ProductoCreateDto productoDto);
        Task<ProductoReadDto> ObtenerProductoPorIdAsync(int id);
        Task<IEnumerable<ProductoReadDto>> ObtenerProductosAsync(ProductoFiltroDto filtro);
        Task<ProductoReadDto> ActualizarProducto(int id, ProductoUpdateDto productoDto);
        Task EditarEstadoProducto(int id, bool nuevoEstado);
    }
}
