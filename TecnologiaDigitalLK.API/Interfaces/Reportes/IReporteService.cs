using TecnologiaDigitalLK.API.DTOs.Alertas;
using TecnologiaDigitalLK.API.DTOs.CierreCaja;

namespace TecnologiaDigitalLK.API.Interfaces.Reportes
{
    public interface IReporteService
    {
        Task<CierreDiarioReadDto> ObtenerCierreDiario(int sucursalId);
        Task<AlertasInventarioReadDto> ObtenerAlertasInventario(int sucursalId);
    }
}
