using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TecnologiaDigitalLK.API.DTOs.Traslados;
using TecnologiaDigitalLK.API.Interfaces.Traslados;

namespace TecnologiaDigitalLK.API.Controllers.Traslados
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TrasladoController : ControllerBase 
    {

        private readonly ITrasladoService _trasladoService;

        public TrasladoController(ITrasladoService trasladoService)
        {
            _trasladoService = trasladoService;
        }
        private int ObtenerUsuarioIdDelToken()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null)
                throw new UnauthorizedAccessException("Token inválido o sin identificador.");
            return int.Parse(claim.Value);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TrasladosReadDto>> CrearTraslado([FromBody] TrasladosCreateDto trasladoDto)
        {
            var usuarioId = ObtenerUsuarioIdDelToken();

            var trasladoCreado = await _trasladoService.CrearTraslado(usuarioId, trasladoDto);
            return CreatedAtAction(nameof(VerTrasladoPorId), new { id = trasladoCreado.Id }, trasladoCreado);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TrasladosReadDto>> VerTrasladoPorId(int id)
        {
            var traslado = await _trasladoService.VerTrasladoPorId(id);
            return Ok(traslado);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TrasladosReadDto>>> ObtenerTraslados([FromQuery] TrasladoFiltroDto filtro)
        {
            var traslados = await _trasladoService.ObtenerTraslados(filtro);
            return Ok(traslados);
        }
    }
}
