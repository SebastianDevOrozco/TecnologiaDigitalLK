using TecnologiaDigitalLK.API.DTOs.Traslados;

namespace TecnologiaDigitalLK.API.Interfaces.Traslados
{
    public interface ITrasladoService
    {
        Task<TrasladosReadDto> CrearTraslado(int usuarioId, TrasladosCreateDto trasladoDto);
        Task<TrasladosReadDto> VerTrasladoPorId(int trasladoId);
        Task<IEnumerable<TrasladosReadDto>> ObtenerTraslados(TrasladoFiltroDto filtro);
    }
}
