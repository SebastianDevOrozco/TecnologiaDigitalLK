using TecnologiaDigitalLK.API.DTOs.Compras;

namespace TecnologiaDigitalLK.API.Interfaces.Compras
{
    public interface ICompraService
    {
        Task<CompraReadDto> CrearCompra(int usuarioId, CompraCreateDto compraDto);
        Task<IEnumerable<CompraReadDto>> ObtenerCompras(CompraFiltroDto filtro);
        Task<CompraReadDto> ObtenerCompraPorId(int id);
        Task AnularCompra(int id);
    }
}
