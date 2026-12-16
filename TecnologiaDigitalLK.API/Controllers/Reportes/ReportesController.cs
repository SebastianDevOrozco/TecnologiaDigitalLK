using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TecnologiaDigitalLK.API.DTOs.Alertas;
using TecnologiaDigitalLK.API.DTOs.CierreCaja;
using TecnologiaDigitalLK.API.Interfaces.Reportes;

namespace TecnologiaDigitalLK.API.Controllers.Reportes
{

    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportesController : ControllerBase
    {
        private readonly IReporteService _reporteService;

        public ReportesController(IReporteService reporteService)
        {
            _reporteService = reporteService;
        }

        private int ObtenerDatosDelToken()
        {
            var sucursalClaim = User.FindFirst("SucursalId");
            if (sucursalClaim == null || !int.TryParse(sucursalClaim.Value, out var sucursalId))
                throw new UnauthorizedAccessException("El usuario no tiene una sucursal asignada en el token.");

            return sucursalId;
        }

        [HttpGet("cierre-diario")]
        public async Task<ActionResult<CierreDiarioReadDto>> ObtenerCierreDiario()
        {
            var sucursalId = ObtenerDatosDelToken();

            var cierre = await _reporteService.ObtenerCierreDiario(sucursalId);
            return Ok(cierre);
        }

        [HttpGet("alertas/{sucursalId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AlertasInventarioReadDto>> ObtenerAlertas(int sucursalId)
        {
            var alertas = await _reporteService.ObtenerAlertasInventario(sucursalId);
            return Ok(alertas);
        }
    }
}
