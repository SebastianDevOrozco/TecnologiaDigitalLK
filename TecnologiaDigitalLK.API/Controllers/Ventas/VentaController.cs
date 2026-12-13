using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TecnologiaDigitalLK.API.DTOs.Ventas;
using TecnologiaDigitalLK.API.Interfaces.Ventas;

namespace TecnologiaDigitalLK.API.Controllers.Ventas
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class VentaController : ControllerBase
    {
        private readonly IVentaService _ventaService;

        public VentaController(IVentaService ventaService)
        {
            _ventaService = ventaService;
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
        public async Task<ActionResult<VentaReadDto>> CrearVenta([FromBody] VentaCreateDto ventaDto)
        {
            var (usuarioId, sucursalId) = ObtenerDatosDelToken();

            var ventaCreada = await _ventaService.CrearVenta(usuarioId, sucursalId, ventaDto);
            return CreatedAtAction(nameof(ObtenerVentaPorId), new { id = ventaCreada.Id }, ventaCreada);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<VentaReadDto>>> ObtenerVentas([FromQuery] VentaFiltroDto filtro)
        {
            var ventas = await _ventaService.ObtenerVentas(filtro);
            return Ok(ventas);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<VentaReadDto>> ObtenerVentaPorId(int id)
        {
            var venta = await _ventaService.ObtenerVentaPorId(id);
            return Ok(venta);
        }

        [HttpPatch("{id}/anular")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AnularVenta(int id)
        {
            await _ventaService.AnularVenta(id);
            return NoContent();
        }
    }
}
