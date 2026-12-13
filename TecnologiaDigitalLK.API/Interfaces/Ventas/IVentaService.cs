using TecnologiaDigitalLK.API.DTOs.Ventas;

namespace TecnologiaDigitalLK.API.Interfaces.Ventas
{
    public interface IVentaService
    {
        Task<VentaReadDto> CrearVenta(int usuarioId, int sucursalId, VentaCreateDto ventaDto);
        Task<IEnumerable<VentaReadDto>> ObtenerVentas(VentaFiltroDto filtro);
        Task<VentaReadDto> ObtenerVentaPorId(int id);
        Task AnularVenta(int id);
    }
}
