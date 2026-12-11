using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.Compras;
using TecnologiaDigitalLK.API.Interfaces.Compras;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Servicios.Compras
{
    public class CompraService : ICompraService 
    {
        private readonly IMapper _mapper;
        private readonly AppDbContext _appDbContext;

        public CompraService(IMapper mapper, AppDbContext appDbContext)
        {
            _mapper = mapper;
            _appDbContext = appDbContext;
        }

        public async Task<CompraReadDto> CrearCompra(int usuarioId, CompraCreateDto compraDto)
        {
            //VALIDACIONES
            await ValidacionSucursal(compraDto.SucursalId);
            await ValidacionUsuario(usuarioId);
            var (productosIds, productosDb) = await ValidacionProductos(compraDto);

            //TRANSACCION
            // 5. Iniciar transacción atómica (Compra + Detalles + Stock + CostoAdquisicion)
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                var nuevaCompra = _mapper.Map<Compra>(compraDto);
                nuevaCompra.UsuarioId = usuarioId;

                decimal totalCompra = 0;

                // Cargar los registros de stock existentes para esos productos en la sucursal destino
                var stocksExistentes = await _appDbContext.StocksSucursal
                    .Where(ss => ss.SucursalId == compraDto.SucursalId && productosIds.Contains(ss.ProductoId))
                    .ToDictionaryAsync(ss => ss.ProductoId);

                foreach (var item in compraDto.Detalles)
                {
                    var producto = productosDb[item.ProductoId];

                    var subtotal = item.Cantidad * item.CostoUnitario;
                    totalCompra += subtotal;

                    // Crear el detalle con el costo histórico de esta compra
                    var detalle = _mapper.Map<DetalleCompra>(item);
                    detalle.Subtotal = subtotal;

                    nuevaCompra.Detalles.Add(detalle);

                    // Actualizar el último costo de adquisición en el catálogo de productos
                    producto.CostoAdquisicion = item.CostoUnitario;

                    // Incrementar el stock en la sucursal (o crear el registro si aún no existía ahí)
                    if (stocksExistentes.TryGetValue(item.ProductoId, out var stockActual))
                    {
                        stockActual.CantidadActual += item.Cantidad;
                    }
                    else
                    {
                        var nuevoStock = new StockSucursal
                        {
                            SucursalId = compraDto.SucursalId,
                            ProductoId = item.ProductoId,
                            CantidadActual = item.Cantidad
                        };
                        _appDbContext.StocksSucursal.Add(nuevoStock);
                    }
                }

                nuevaCompra.TotalCompra = totalCompra;

                _appDbContext.Compras.Add(nuevaCompra);
                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                // Retornar la compra completa con sus relaciones cargadas
                return await ObtenerCompraPorId(nuevaCompra.Id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<IEnumerable<CompraReadDto>> ObtenerCompras(CompraFiltroDto filtro)
        {
            var query = _appDbContext.Compras
                .AsNoTracking()
                .Include(c => c.Sucursal)
                .Include(c => c.Usuario)
                .Include(c => c.Detalles)
                    .ThenInclude(d => d.Producto)
                .AsQueryable();

            // 1. Filtro de texto (busca coincidencias parciales en NumeroFactura o Proveedor)
            if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
            {
                var busqueda = filtro.Busqueda.Trim().ToLower();
                query = query.Where(c =>
                    (c.NumeroFactura != null && c.NumeroFactura.ToLower().Contains(busqueda)) ||
                    (c.Proveedor != null && c.Proveedor.ToLower().Contains(busqueda)));
            }

            // 2. Filtro por sucursal
            if (filtro.SucursalId.HasValue)
            {
                query = query.Where(c => c.SucursalId == filtro.SucursalId.Value);
            }

            // 3. Filtro por fecha de inicio (desde las 00:00:00 de ese día)
            if (filtro.FechaInicio.HasValue)
            {
                var fechaInicio = filtro.FechaInicio.Value.Date;
                query = query.Where(c => c.FechaCompra >= fechaInicio);
            }

            // 4. Filtro por fecha fin (incluye todo el día hasta las 23:59:59)
            if (filtro.FechaFin.HasValue)
            {
                var fechaFinExclusiva = filtro.FechaFin.Value.Date.AddDays(1);
                query = query.Where(c => c.FechaCompra < fechaFinExclusiva);
            }

            // 5. Filtro por estado (activas o anuladas)
            if (filtro.Activo.HasValue)
            {
                query = query.Where(c => c.Activo == filtro.Activo.Value);
            }

            var compras = await query
                .OrderByDescending(c => c.FechaCompra)
                .ToListAsync();

            return _mapper.Map<IEnumerable<CompraReadDto>>(compras);
        }
        public async Task<CompraReadDto> ObtenerCompraPorId(int id)
        {
            var compra = await _appDbContext.Compras
                .AsNoTracking()
                .Include(c => c.Sucursal)
                .Include(c => c.Usuario)
                .Include(c => c.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
                throw new KeyNotFoundException($"No se encontró la compra con ID {id}.");

            return _mapper.Map<CompraReadDto>(compra);
        }

        public async Task AnularCompra(int id)
        {
            
            var compra = await ValidacionCompra(id);

            //Iniciar transacción atómica

            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                var productosIds = compra.Detalles.Select(d => d.ProductoId).ToList();

                var stocksSucursal = await _appDbContext.StocksSucursal
                    .Where(ss => ss.SucursalId == compra.SucursalId && productosIds.Contains(ss.ProductoId))
                    .ToDictionaryAsync(ss => ss.ProductoId);

                //Validar disponibilidad y descontar el stock ingresado por la compra
                foreach (var detalle in compra.Detalles)
                {
                    if (!stocksSucursal.TryGetValue(detalle.ProductoId, out var stockActual) ||
                        stockActual.CantidadActual < detalle.Cantidad)
                    {
                        var disponible = stockActual?.CantidadActual ?? 0;
                        throw new InvalidOperationException(
                            $"No se puede anular la compra porque el producto '{detalle.Producto.Nombre}' " +
                            $"solo tiene {disponible} unidades en stock y se intentan revertir {detalle.Cantidad}.");
                    }

                    stockActual.CantidadActual -= detalle.Cantidad;
                }

                //Cambiar estado lógico de la compra
                compra.Activo = false;

                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<Compra> ValidacionCompra(int id)
        {
            var compra = await _appDbContext.Compras
                .Include(c => c.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
                throw new KeyNotFoundException($"No se encontró la compra con ID {id}.");

            if (!compra.Activo)
                throw new InvalidOperationException($"La compra con ID {id} ya se encuentra anulada.");

            return compra;
        }

        private async Task ValidacionSucursal(int id)
        {
            //Validar que la sucursal exista y esté activa
            var sucursalExiste = await _appDbContext.Sucursales
                .AnyAsync(s => s.Id == id && s.Activo == true);

            if (!sucursalExiste)
                throw new KeyNotFoundException($"La sucursal con ID {id} no existe o está inactiva.");
        }

        private async Task ValidacionUsuario(int id)
        {
            //Validar que el usuario exista y esté activo
            var usuarioExiste = await _appDbContext.Usuarios
                .AnyAsync(u => u.Id == id && u.Activo == true);

            if (!usuarioExiste)
                throw new KeyNotFoundException($"El usuario con ID {id} no existe o está inactivo.");
        }

        private async Task<(List<int> productosIds, Dictionary<int, Producto> productosDb)> ValidacionProductos(CompraCreateDto compraDto)
        {
            // Validar productos duplicados 
            var productosIds = compraDto.Detalles.Select(d => d.ProductoId).ToList();
            if (productosIds.Count != productosIds.Distinct().Count())
                throw new ArgumentException("No se permiten productos repetidos en los detalles de una misma compra. Agrupa sus cantidades en un solo ítem.");

            // Cargar todos los productos involucrados de una sola vez
            var productosDb = await _appDbContext.Productos
                .Where(p => productosIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            if (productosDb.Count != productosIds.Count)
                throw new KeyNotFoundException("Uno o más productos especificados no existen.");

            //Validar que ninguno esté inactivo
            var productoInactivo = productosDb.Values.FirstOrDefault(p => !p.Activo);
            if (productoInactivo != null)
                throw new InvalidOperationException($"El producto '{productoInactivo.Nombre}' (ID {productoInactivo.Id}) está inactivo y no puede recibir compras.");

            return (productosIds, productosDb);
        }

    }
}
