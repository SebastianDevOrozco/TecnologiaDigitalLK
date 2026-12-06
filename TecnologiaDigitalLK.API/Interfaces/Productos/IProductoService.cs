using TecnologiaDigitalLK.API.DTOs.Productos;

namespace TecnologiaDigitalLK.API.Interfaces.Productos
{
    public interface IProductoService
    {
        Task<ProductoReadDto> CrearProducto(ProductoCreateDto productoDto);
        Task<ProductoReadDto> ObtenerProductoPorId(int id);
        Task<IEnumerable<ProductoReadDto>> ObtenerProductos(ProductoFiltroDto filtro);
        Task<ProductoReadDto> ActualizarProducto(int id, ProductoUpdateDto productoDto);
        Task EditarEstadoProducto(int id, bool nuevoEstado);
    }
}
