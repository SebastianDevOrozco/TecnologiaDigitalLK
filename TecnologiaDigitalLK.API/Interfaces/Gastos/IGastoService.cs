using TecnologiaDigitalLK.API.DTOs.Gastos;

namespace TecnologiaDigitalLK.API.Interfaces.Gastos
{
    public interface IGastoService
    {
        Task<GastoReadDto> CrearGasto(int usuarioId, int sucursalId, GastoCreateDto gastoDto);
        Task<IEnumerable<GastoReadDto>> ObtenerGastos(DateTime? fecha, int? sucursalId);
        Task<GastoReadDto> ObtenerGastoPorId(int id);
        Task AnularGasto(int id);
    }
}
