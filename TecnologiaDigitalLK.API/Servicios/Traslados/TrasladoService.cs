using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.Traslados;
using TecnologiaDigitalLK.API.Interfaces.Traslados;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Servicios.Traslados
{
    public class TrasladoService : ITrasladoService
    {
        private readonly IMapper _mapper;
        private readonly AppDbContext _appDbContext; 

        public TrasladoService(IMapper mapper, AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
            _mapper = mapper;
        }

        public async Task<TrasladosReadDto> CrearTraslado(int usuarioId, TrasladosCreateDto trasladoDto)
        {
            // 1. VALIDACIONES PREVIAS
            await ValidacionSucursales(trasladoDto.SucursalOrigenId, trasladoDto.SucursalDestinoId);
            await ValidacionUsuario(usuarioId);
            var (productosIds, productosDb) = await ValidacionProductos(trasladoDto);

            // 2. TRANSACCIÓN ATÓMICA (Traslado + Detalles + Resta en Origen + Suma en Destino)
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                var nuevoTraslado = _mapper.Map<Traslado>(trasladoDto);
                nuevoTraslado.UsuarioId = usuarioId;

                // Cargar stocks actuales de los productos involucrados en AMBAS sucursales en dos consultas limpias
                var stocksOrigen = await _appDbContext.StocksSucursal
                    .Where(ss => ss.SucursalId == trasladoDto.SucursalOrigenId && productosIds.Contains(ss.ProductoId))
                    .ToDictionaryAsync(ss => ss.ProductoId);

                var stocksDestino = await _appDbContext.StocksSucursal
                    .Where(ss => ss.SucursalId == trasladoDto.SucursalDestinoId && productosIds.Contains(ss.ProductoId))
                    .ToDictionaryAsync(ss => ss.ProductoId);

                foreach (var item in trasladoDto.Detalles)
                {
                    var producto = productosDb[item.ProductoId];

                    // Validar disponibilidad en la sucursal origen
                    if (!stocksOrigen.TryGetValue(item.ProductoId, out var stockOrigenActual) ||
                        stockOrigenActual.CantidadActual < item.Cantidad)
                    {
                        var disponible = stockOrigenActual?.CantidadActual ?? 0;
                        throw new InvalidOperationException(
                            $"Stock insuficiente en la sucursal de origen para el producto '{producto.Nombre}' (ID {producto.Id}). " +
                            $"Disponible: {disponible}, solicitado para traslado: {item.Cantidad}.");
                    }

                    // Descontar en sucursal origen
                    stockOrigenActual.CantidadActual -= item.Cantidad;

                    // Incrementar en sucursal destino (o crear el registro si el producto nunca había estado allá)
                    if (stocksDestino.TryGetValue(item.ProductoId, out var stockDestinoActual))
                    {
                        stockDestinoActual.CantidadActual += item.Cantidad;
                    }
                    else
                    {
                        var nuevoStockDestino = new StockSucursal
                        {
                            SucursalId = trasladoDto.SucursalDestinoId,
                            ProductoId = item.ProductoId,
                            CantidadActual = item.Cantidad
                        };
                        _appDbContext.StocksSucursal.Add(nuevoStockDestino);
                    }

                    // Mapear y agregar el detalle (sin duplicados porque Detalles tiene .Ignore() en el profile)
                    var detalle = _mapper.Map<DetalleTraslado>(item);
                    nuevoTraslado.DetallesTraslado.Add(detalle);
                }

                _appDbContext.Traslados.Add(nuevoTraslado);
                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return await VerTrasladoPorId(nuevoTraslado.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<TrasladosReadDto> VerTrasladoPorId(int trasladoId)
        {
            var traslado = await _appDbContext.Traslados
                .AsNoTracking()
                .Include(t => t.SucursalOrigen)
                .Include(t => t.SucursalDestino)
                .Include(t => t.Usuario)
                .Include(t => t.DetallesTraslado)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(t => t.Id == trasladoId);

            if (traslado == null)
                throw new KeyNotFoundException($"No se encontró el traslado con ID {trasladoId}.");

            return _mapper.Map<TrasladosReadDto>(traslado);
        }

        public async Task<IEnumerable<TrasladosReadDto>> ObtenerTraslados(TrasladoFiltroDto filtro)
        {
            var query = _appDbContext.Traslados
                .AsNoTracking()
                .Include(t => t.SucursalOrigen)
                .Include(t => t.SucursalDestino)
                .Include(t => t.Usuario)
                .Include(t => t.DetallesTraslado)
                    .ThenInclude(d => d.Producto)
                .AsQueryable();

            // 1. Filtro de texto en observaciones o nombres de sucursales
            if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
            {
                var busqueda = filtro.Busqueda.Trim().ToLower();
                query = query.Where(t =>
                    (t.Observacion != null && t.Observacion.ToLower().Contains(busqueda)) ||
                    t.SucursalOrigen.Nombre.ToLower().Contains(busqueda) ||
                    t.SucursalDestino.Nombre.ToLower().Contains(busqueda));
            }

            // 2. Filtro por sucursal de origen
            if (filtro.SucursalOrigenId.HasValue)
            {
                query = query.Where(t => t.SucursalOrigenId == filtro.SucursalOrigenId.Value);
            }

            // 3. Filtro por sucursal de destino
            if (filtro.SucursalDestinoId.HasValue)
            {
                query = query.Where(t => t.SucursalDestinoId == filtro.SucursalDestinoId.Value);
            }

            // 4. Filtro por fecha de inicio (desde las 00:00:00)
            if (filtro.FechaInicio.HasValue)
            {
                var fechaInicio = filtro.FechaInicio.Value.Date;
                query = query.Where(t => t.FechaHora >= fechaInicio);
            }

            // 5. Filtro por fecha fin (incluye todo el día hasta las 23:59:59)
            if (filtro.FechaFin.HasValue)
            {
                var fechaFinExclusiva = filtro.FechaFin.Value.Date.AddDays(1);
                query = query.Where(t => t.FechaHora < fechaFinExclusiva);
            }

            var traslados = await query
                .OrderByDescending(t => t.FechaHora)
                .ToListAsync();

            return _mapper.Map<IEnumerable<TrasladosReadDto>>(traslados);
        }

        private async Task ValidacionSucursales(int sucursalOrigenId, int sucursalDestinoId)
        {
            if (sucursalOrigenId == sucursalDestinoId)
                throw new ArgumentException("La sucursal de origen y la sucursal de destino no pueden ser la misma.");

            var sucursalesActivas = await _appDbContext.Sucursales
                .Where(s => (s.Id == sucursalOrigenId || s.Id == sucursalDestinoId) && s.Activo)
                .Select(s => s.Id)
                .ToListAsync();

            if (!sucursalesActivas.Contains(sucursalOrigenId))
                throw new KeyNotFoundException($"La sucursal de origen con ID {sucursalOrigenId} no existe o está inactiva.");

            if (!sucursalesActivas.Contains(sucursalDestinoId))
                throw new KeyNotFoundException($"La sucursal de destino con ID {sucursalDestinoId} no existe o está inactiva.");
        }

        private async Task ValidacionUsuario(int id)
        {
            var usuarioExiste = await _appDbContext.Usuarios
                .AnyAsync(u => u.Id == id && u.Activo);

            if (!usuarioExiste)
                throw new KeyNotFoundException($"El usuario con ID {id} no existe o está inactivo.");
        }

        private async Task<(List<int> productosIds, Dictionary<int, Producto> productosDb)> ValidacionProductos(TrasladosCreateDto trasladoDto)
        {
            if (trasladoDto.Detalles == null || !trasladoDto.Detalles.Any())
                throw new ArgumentException("El traslado debe contener al menos un producto en los detalles.");

            var productosIds = trasladoDto.Detalles.Select(d => d.ProductoId).ToList();
            if (productosIds.Count != productosIds.Distinct().Count())
                throw new ArgumentException("No se permiten productos repetidos en un mismo traslado. Agrupa sus cantidades en un solo ítem.");

            var productosDb = await _appDbContext.Productos
                .Where(p => productosIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            if (productosDb.Count != productosIds.Count)
                throw new KeyNotFoundException("Uno o más productos especificados no existen.");

            var productoInactivo = productosDb.Values.FirstOrDefault(p => !p.Activo);
            if (productoInactivo != null)
                throw new InvalidOperationException($"El producto '{productoInactivo.Nombre}' (ID {productoInactivo.Id}) está inactivo y no puede ser trasladado.");

            return (productosIds, productosDb);
        }
    }
}
