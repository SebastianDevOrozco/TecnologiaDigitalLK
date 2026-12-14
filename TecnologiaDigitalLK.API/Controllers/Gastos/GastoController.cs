using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TecnologiaDigitalLK.API.DTOs.Gastos;
using TecnologiaDigitalLK.API.Interfaces.Gastos;

namespace TecnologiaDigitalLK.API.Controllers.Gastos
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class GastoController : ControllerBase
    {
        private readonly IGastoService _gastoService;

        public GastoController(IGastoService gastoService)
        {
            _gastoService = gastoService;
        }

        private (int usuarioId, int sucursalId) ObtenerDatosDelToken()
        {
            var usuarioClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (usuarioClaim == null || !int.TryParse(usuarioClaim.Value, out var usuarioId))
                throw new UnauthorizedAccessException("Token inválido o sin identificador de usuario.");

            var sucursalClaim = User.FindFirst("SucursalId");
            if (sucursalClaim == null || !int.TryParse(sucursalClaim.Value, out var sucursalId))
                throw new UnauthorizedAccessException("El usuario no tiene una sucursal asignada en el token.");

            return (usuarioId, sucursalId);
        }

        [HttpPost]
        public async Task<ActionResult<GastoReadDto>> CrearGasto([FromBody] GastoCreateDto gastoDto)
        {
            var (usuarioId, sucursalId) = ObtenerDatosDelToken();

            var gastoCreado = await _gastoService.CrearGasto(usuarioId, sucursalId, gastoDto);
            return CreatedAtAction(nameof(ObtenerGastoPorId), new { id = gastoCreado.Id }, gastoCreado);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<GastoReadDto>>> ObtenerGastos(
        [FromQuery] DateTime? fecha,
        [FromQuery] int? sucursalId)
        {
            var gastos = await _gastoService.ObtenerGastos(fecha, sucursalId);
            return Ok(gastos);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<GastoReadDto>> ObtenerGastoPorId(int id)
        {
            var gasto = await _gastoService.ObtenerGastoPorId(id);
            return Ok(gasto);
        }

        [HttpPatch("{id}/anular")]
        [Authorize(Roles = "Admin,Administrador")]
        public async Task<IActionResult> AnularGasto(int id)
        {
            await _gastoService.AnularGasto(id);
            return NoContent();
        }
    }
}
