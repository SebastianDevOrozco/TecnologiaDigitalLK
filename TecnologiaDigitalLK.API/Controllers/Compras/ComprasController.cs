using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TecnologiaDigitalLK.API.DTOs.Compras;
using TecnologiaDigitalLK.API.Interfaces.Compras;
using TecnologiaDigitalLK.API.Interfaces.Productos;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Controllers.Compras
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ComprasController : ControllerBase
    {

        private readonly ICompraService _compraService;

        public ComprasController(ICompraService compraService)
        {
            _compraService = compraService;
        }

        //metodo para refactorizar el codigo y obtener el token
        private int ObtenerUsuarioIdDelToken()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            //error en caso de que el token venga corrupto
            if (claim == null)
                throw new UnauthorizedAccessException("Token inválido o sin identificador.");
            return int.Parse(claim.Value);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<CompraReadDto>> CrearCompra([FromBody] CompraCreateDto compraDto)
        {
            var usuarioId = ObtenerUsuarioIdDelToken();

            var compraCreada = await _compraService.CrearCompra(usuarioId, compraDto);
            return CreatedAtAction(nameof(ObtenerCompraPorId), new { id = compraCreada.Id }, compraCreada);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CompraReadDto>>> ObtenerCompras([FromQuery] CompraFiltroDto filtro)
        {
            var compras = await _compraService.ObtenerCompras(filtro);
            return Ok(compras);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CompraReadDto>> ObtenerCompraPorId(int id)
        {
                var compra = await _compraService.ObtenerCompraPorId(id);
                return Ok(compra);
        }

        [HttpPatch("{id}/anular")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AnularCompra(int id)
        {
            await _compraService.AnularCompra(id);
            return NoContent();
        }

    }
}
