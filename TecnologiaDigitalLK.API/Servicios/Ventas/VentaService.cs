using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.Ventas;
using TecnologiaDigitalLK.API.Interfaces.Ventas;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Servicios.Ventas
{
    public class VentaService : IVentaService 
    {
        private readonly IMapper _mapper;
        private readonly AppDbContext _appDbContext;

        public VentaService(IMapper mapper, AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
            _mapper = mapper;
        }

        public async Task<VentaReadDto> CrearVenta(int usuarioId, int sucursalId, VentaCreateDto ventaDto)
        {
            // 1. VALIDACIONES 
            await ValidacionSucursal(sucursalId);
            await ValidacionUsuario(usuarioId);
            var (productosIds, productosDb) = await ValidacionProductos(ventaDto);

            // 2. TRANSACCIÓN ATÓMICA (Venta + Detalles + Descuento de Stock)
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                var nuevaVenta = _mapper.Map<Venta>(ventaDto);
                nuevaVenta.UsuarioId = usuarioId;
                nuevaVenta.SucursalId = sucursalId;

                var stocksSucursal = await _appDbContext.StocksSucursal
                    .Where(ss => ss.SucursalId == sucursalId && productosIds.Contains(ss.ProductoId))
                    .ToDictionaryAsync(ss => ss.ProductoId);

                decimal totalVenta = 0;
                decimal utilidadNetaTotal = 0;

                foreach (var item in ventaDto.DetallesVenta)
                {
                    var producto = productosDb[item.ProductoId];

                    // Validar disponibilidad en bodega
                    if (!stocksSucursal.TryGetValue(item.ProductoId, out var stockActual) ||
                        stockActual.CantidadActual < item.Cantidad)
                    {
                        var disponible = stockActual?.CantidadActual ?? 0;
                        throw new InvalidOperationException(
                            $"Stock insuficiente para el producto '{producto.Nombre}' (ID {producto.Id}). " +
                            $"Disponible en sucursal: {disponible}, solicitado: {item.Cantidad}.");
                    }

                    // Evitar vender por debajo del costo de adquisición
                    if (item.PrecioVendido < producto.CostoAdquisicion)
                    {
                        throw new InvalidOperationException(
                            $"El precio vendido ({item.PrecioVendido:C}) para '{producto.Nombre}' " +
                            $"no puede ser menor a su costo de adquisición ({producto.CostoAdquisicion:C}).");
                    }

                    // Descontar el stock vendido
                    stockActual.CantidadActual -= item.Cantidad;

                    // Mapear detalle y calcular sus montos persistidos
                    var detalle = _mapper.Map<DetalleVenta>(item);
                    detalle.CostoHistorico = producto.CostoAdquisicion;
                    detalle.Subtotal = item.Cantidad * item.PrecioVendido;
                    detalle.UtilidadNeta = (item.PrecioVendido - detalle.CostoHistorico) * item.Cantidad;

                    nuevaVenta.DetallesVenta.Add(detalle);

                    // Acumular totales de la cabecera
                    totalVenta += detalle.Subtotal;
                    utilidadNetaTotal += detalle.UtilidadNeta;
                }

                nuevaVenta.TotalVenta = totalVenta;
                nuevaVenta.UtilidadNetaTotal = utilidadNetaTotal;

                _appDbContext.Ventas.Add(nuevaVenta);
                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return await ObtenerVentaPorId(nuevaVenta.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<IEnumerable<VentaReadDto>> ObtenerVentas(VentaFiltroDto filtro)
        {
            var query = _appDbContext.Ventas
        .AsNoTracking()
        .Include(v => v.Sucursal)
        .Include(v => v.Usuario)
        .Include(v => v.MetodoPago)
        .Include(v => v.DetallesVenta)
            .ThenInclude(d => d.Producto)
        .AsQueryable();

            // 1. Filtro de texto (cliente, número de factura o nombres de sucursal/vendedor)
            if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
            {
                var busqueda = filtro.Busqueda.Trim().ToLower();
                query = query.Where(v =>
                    v.Sucursal.Nombre.ToLower().Contains(busqueda) ||
                    v.Usuario.Nombre.ToLower().Contains(busqueda));
            }

            // 2. Filtro por sucursal
            if (filtro.SucursalId.HasValue)
            {
                query = query.Where(v => v.SucursalId == filtro.SucursalId.Value);
            }

            // 3. Filtro por vendedor
            if (filtro.UsuarioId.HasValue)
            {
                query = query.Where(v => v.UsuarioId == filtro.UsuarioId.Value);
            }

            // 4. Filtro por método de pago
            // 4. Filtro por método de pago
            if (filtro.MetodoPago.HasValue)
            {
                query = query.Where(v => v.MetodoPagoId == filtro.MetodoPago.Value);
            }

            // 5. Filtro por fecha de inicio (desde las 00:00:00)
            if (filtro.FechaInicio.HasValue)
            {
                var fechaInicio = filtro.FechaInicio.Value.Date;
                query = query.Where(v => v.FechaHora >= fechaInicio);
            }

            // 6. Filtro por fecha fin (incluye todo el día hasta las 23:59:59)
            if (filtro.FechaFin.HasValue)
            {
                var fechaFinExclusiva = filtro.FechaFin.Value.Date.AddDays(1);
                query = query.Where(v => v.FechaHora < fechaFinExclusiva);
            }

            // 7. Filtro por estado (activas o anuladas)
            if (filtro.Activo.HasValue)
            {
                query = query.Where(v => v.Activo == filtro.Activo.Value);
            }

            var ventas = await query
                .OrderByDescending(v => v.FechaHora)
                .ToListAsync();

            return _mapper.Map<IEnumerable<VentaReadDto>>(ventas);
        }
        public async Task<VentaReadDto> ObtenerVentaPorId(int id)
        {
            var venta = await _appDbContext.Ventas
        .AsNoTracking()
        .Include(v => v.Sucursal)
        .Include(v => v.Usuario)
        .Include(v => v.MetodoPago)
        .Include(v => v.DetallesVenta)
            .ThenInclude(d => d.Producto)
        .FirstOrDefaultAsync(v => v.Id == id);

            if (venta == null)
                throw new KeyNotFoundException($"No se encontró la venta con ID {id}.");

            return _mapper.Map<VentaReadDto>(venta);
        }
        public async Task AnularVenta(int id)
        {
            // 1. Cargar la venta junto con sus detalles
            var venta = await _appDbContext.Ventas
                .Include(v => v.DetallesVenta)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venta == null)
                throw new KeyNotFoundException($"No se encontró la venta con ID {id}.");

            if (!venta.Activo)
                throw new InvalidOperationException($"La venta con ID {id} ya se encuentra anulada.");

            // 2. TRANSACCIÓN ATÓMICA (Marcar venta como anulada + Devolver stock a sucursal)
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                var productosIds = venta.DetallesVenta.Select(d => d.ProductoId).ToList();

                // Traer los registros de inventario actuales en la sucursal de la venta
                var stocksSucursal = await _appDbContext.StocksSucursal
                    .Where(ss => ss.SucursalId == venta.SucursalId && productosIds.Contains(ss.ProductoId))
                    .ToDictionaryAsync(ss => ss.ProductoId);

                foreach (var detalle in venta.DetallesVenta)
                {
                    if (stocksSucursal.TryGetValue(detalle.ProductoId, out var stockActual))
                    {
                        // Reintegrar la cantidad vendida al inventario
                        stockActual.CantidadActual += detalle.Cantidad;
                    }
                    else
                    {
                        // Respaldo defensivo en caso de que el registro de stock hubiera sido eliminado
                        var nuevoStock = new StockSucursal
                        {
                            SucursalId = venta.SucursalId,
                            ProductoId = detalle.ProductoId,
                            CantidadActual = detalle.Cantidad
                        };
                        _appDbContext.StocksSucursal.Add(nuevoStock);
                    }
                }

                // Anulación lógica (conserva la trazabilidad en base de datos)
                venta.Activo = false;

                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task ValidacionSucursal(int sucursalId)
        {
            var sucursalExiste = await _appDbContext.Sucursales
                .AnyAsync(s => s.Id == sucursalId && s.Activo);

            if (!sucursalExiste)
                throw new KeyNotFoundException($"La sucursal con ID {sucursalId} no existe o está inactiva.");
        }

        private async Task ValidacionUsuario(int usuarioId)
        {
            var usuarioExiste = await _appDbContext.Usuarios
                .AnyAsync(u => u.Id == usuarioId && u.Activo);

            if (!usuarioExiste)
                throw new KeyNotFoundException($"El usuario con ID {usuarioId} no existe o está inactivo.");
        }

        private async Task<(List<int> productosIds, Dictionary<int, Producto> productosDb)> ValidacionProductos(VentaCreateDto ventaDto)
        {
            if (ventaDto.DetallesVenta == null || !ventaDto.DetallesVenta.Any())
                throw new ArgumentException("La venta debe contener al menos un producto en los detalles.");

            var productosIds = ventaDto.DetallesVenta.Select(d => d.ProductoId).ToList();
            if (productosIds.Count != productosIds.Distinct().Count())
                throw new ArgumentException("No se permiten productos repetidos en una misma venta. Agrupa sus cantidades en un solo ítem.");

            var productosDb = await _appDbContext.Productos
                .Where(p => productosIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            if (productosDb.Count != productosIds.Count)
                throw new KeyNotFoundException("Uno o más productos especificados no existen.");

            var productoInactivo = productosDb.Values.FirstOrDefault(p => !p.Activo);
            if (productoInactivo != null)
                throw new InvalidOperationException($"El producto '{productoInactivo.Nombre}' (ID {productoInactivo.Id}) está inactivo y no puede venderse.");

            return (productosIds, productosDb);
        }
    }
}
