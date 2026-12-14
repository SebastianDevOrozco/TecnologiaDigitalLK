using AutoMapper;
using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.Gastos;
using TecnologiaDigitalLK.API.Interfaces.Gastos;
using TecnologiaDigitalLK.API.Modelos;
using Microsoft.EntityFrameworkCore;

namespace TecnologiaDigitalLK.API.Servicios
{
    public class GastoService : IGastoService
    {
        private readonly AppDbContext _appDbContext;
        private readonly IMapper _mapper;

        public GastoService(AppDbContext appDbContext, IMapper mapper)
        {
            _appDbContext = appDbContext;
            _mapper = mapper;
        }

        public async Task<GastoReadDto> CrearGasto(int usuarioId, int sucursalId, GastoCreateDto gastoDto)
        {
            await ValidarSucursal(sucursalId);
            await ValidarUsuario(usuarioId);

            var nuevoGasto = _mapper.Map<Gasto>(gastoDto);
            nuevoGasto.UsuarioId = usuarioId;
            nuevoGasto.SucursalId = sucursalId;
            nuevoGasto.FechaHora = DateTime.UtcNow;

            _appDbContext.Gastos.Add(nuevoGasto);
            await _appDbContext.SaveChangesAsync();

            return await ObtenerGastoPorId(nuevoGasto.Id);
        }

        public async Task<GastoReadDto> ObtenerGastoPorId(int id)
        {
            var gasto = await _appDbContext.Gastos
                .AsNoTracking()
                .Include(g => g.Sucursal)
                .Include(g => g.Usuario)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (gasto == null)
                throw new KeyNotFoundException($"No se encontró el gasto con ID {id}.");

            return _mapper.Map<GastoReadDto>(gasto);
        }

        public async Task<IEnumerable<GastoReadDto>> ObtenerGastos(DateTime? fecha, int? sucursalId)
        {
            var query = _appDbContext.Gastos
                .AsNoTracking()
                .Include(g => g.Sucursal)
                .Include(g => g.Usuario)
                .AsQueryable();

            if (sucursalId.HasValue)
            {
                query = query.Where(g => g.SucursalId == sucursalId.Value);
            }

            if (fecha.HasValue)
            {
                // Convertir el día calendario local (UTC-5 Colombia) a rango UTC para consultar en BD
                var inicioDiaColombia = fecha.Value.Date;
                var finDiaColombia = inicioDiaColombia.AddDays(1);

                var inicioUtc = inicioDiaColombia.AddHours(5);
                var finUtc = finDiaColombia.AddHours(5);

                query = query.Where(g => g.FechaHora >= inicioUtc && g.FechaHora < finUtc);
            }

            var gastos = await query
                .OrderByDescending(g => g.FechaHora)
                .ToListAsync();

            return _mapper.Map<IEnumerable<GastoReadDto>>(gastos);
        }

        public async Task AnularGasto(int id)
        {
            var gasto = await _appDbContext.Gastos.FirstOrDefaultAsync(g => g.Id == id);

            if (gasto == null)
                throw new KeyNotFoundException($"No se encontró el gasto con ID {id}.");

            if (!gasto.Activo)
                throw new InvalidOperationException($"El gasto con ID {id} ya se encuentra anulado.");

            gasto.Activo = false;
            await _appDbContext.SaveChangesAsync();
        }

        // --- VALIDACIONES PRIVADAS ---
        private async Task ValidarSucursal(int sucursalId)
        {
            var existe = await _appDbContext.Sucursales
                .AnyAsync(s => s.Id == sucursalId && s.Activo);

            if (!existe)
                throw new KeyNotFoundException($"La sucursal con ID {sucursalId} no existe o está inactiva.");
        }

        private async Task ValidarUsuario(int usuarioId)
        {
            var existe = await _appDbContext.Usuarios
                .AnyAsync(u => u.Id == usuarioId && u.Activo);

            if (!existe)
                throw new KeyNotFoundException($"El usuario con ID {usuarioId} no existe o está inactivo.");
        }
    }
}
