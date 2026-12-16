using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.Productos;
using TecnologiaDigitalLK.API.Interfaces.Imagenes;
using TecnologiaDigitalLK.API.Interfaces.Productos;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Servicios.Productos
{
    public class ProductoService : IProductoService
    {
        private readonly AppDbContext _appDbContext;
        private readonly IMapper _mapper;
        private readonly IImagenService _imagenService;

        public ProductoService(AppDbContext context, IMapper mapper, IImagenService imagenService)
        {
            _appDbContext = context;
            _mapper = mapper;
            _imagenService = imagenService;
        }

        public async Task<ProductoReadDto> CrearProducto(ProductoCreateDto productoDto)
        {
            // 1 validaciones 
            await ValidarNombreDeProducto(productoDto.Nombre);
            await ValidarCategoria(productoDto.CategoriaId);
            ValidacionDeCostos(productoDto.CostoAdquisicion, productoDto.PrecioDetal, productoDto.PrecioMayor
                ); // sin await porque es un metodo que no consulta a la DB 
            var sucursales = await ValidarSucursales();

            // 2. Subir imagen a Cloudinary (si se envió archivo)
            string? imagenUrl = null;
            string? imagenPublicId = null;

            if (productoDto.ImagenRuta != null)
            {
                (imagenUrl, imagenPublicId) = await _imagenService.SubirImagenAsync(productoDto.ImagenRuta, "productos");
            }

            // 3. Transacción en MySQL: Producto + Stock inicial por sucursal
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                // Crear producto
                var producto = _mapper.Map<Producto>(productoDto);
                producto.ImagenRuta = imagenUrl;
                producto.ImagenPublicId = imagenPublicId;

                _appDbContext.Productos.Add(producto);
                await _appDbContext.SaveChangesAsync();

                // Crear registros iniciales en StockSucursal (Local 1 y Local 2)
                var stocksIniciales = sucursales.Select(s => new StockSucursal
                {
                    ProductoId = producto.Id,
                    SucursalId = s.Id,
                    CantidadActual = 0
                }).ToList();

                _appDbContext.StocksSucursal.AddRange(stocksIniciales);
                await _appDbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                // Cargar el nombre de la categoria
                await _appDbContext.Entry(producto).Reference(p => p.Categoria).LoadAsync();

                return _mapper.Map<ProductoReadDto>(producto);
            }
            catch
            {
                await transaction.RollbackAsync();

                if (!string.IsNullOrEmpty(imagenPublicId))
                {
                    await _imagenService.EliminarImagenAsync(imagenPublicId);
                }
                throw;
            }
        }

        public async Task<ProductoReadDto> ObtenerProductoPorId(int id)
        {
            var producto = await _appDbContext.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .Include(p => p.StocksSucursal)
                    .ThenInclude(s => s.Sucursal)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (producto == null)
                throw new KeyNotFoundException($"No se encontró el producto con ID {id}.");

            return _mapper.Map<ProductoReadDto>(producto);
        }

        public async Task<IEnumerable<ProductoReadDto>> ObtenerProductos(ProductoFiltroDto filtro)
        {
            var query = _appDbContext.Productos
                .AsNoTracking()
                .Include(p => p.Categoria)
                .AsQueryable();

            if (filtro.SucursalId.HasValue)
            {
                query = query.Include(p => p.StocksSucursal.Where(s => s.SucursalId == filtro.SucursalId.Value))
                             .ThenInclude(s => s.Sucursal);

                if (filtro.SoloConStock == true)
                {
                    query = query.Where(p => p.StocksSucursal.Any(s =>
                        s.SucursalId == filtro.SucursalId.Value && s.CantidadActual > 0));
                }
            }
            else
            {
                query = query.Include(p => p.StocksSucursal)
                             .ThenInclude(s => s.Sucursal);

                if (filtro.SoloConStock == true)
                {
                    query = query.Where(p => p.StocksSucursal.Any(s => s.CantidadActual > 0));
                }
            }

            if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
            {
                var termino = filtro.Busqueda.Trim().ToLower();
                query = query.Where(p =>
                    p.Nombre.ToLower().Contains(termino) ||
                    (p.Codigo != null && p.Codigo.ToLower().Contains(termino)));
            }

            if (filtro.CategoriaId.HasValue)
                query = query.Where(p => p.CategoriaId == filtro.CategoriaId.Value);

            if (filtro.Activo.HasValue)
                query = query.Where(p => p.Activo == filtro.Activo.Value);

            var productos = await query
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ProductoReadDto>>(productos);
        }

        public async Task<ProductoReadDto> ActualizarProducto(int id, ProductoUpdateDto productoDto)
        {
            // 1 validaciones 
            var producto = await ValidarExistenciaProducto(id);
            await ValidarNombreDeProducto(productoDto.Nombre, id);
            await ValidarCategoria(productoDto.CategoriaId);
            ValidacionDeCostos(productoDto.CostoAdquisicion, productoDto.PrecioDetal, productoDto.PrecioMayor); // sin await porque es un metodo que no consulta a la DB 
            var sucursales = await ValidarSucursales();

            // 2. Subir nueva imagen a Cloudinary (si se envió archivo)
            string? imagenAnteriorPublicId = producto.ImagenPublicId;
            string? nuevaImagenUrl = null;
            string? nuevaImagenPublicId = null;

            if (productoDto.ImagenRuta != null)
            {
                (nuevaImagenUrl, nuevaImagenPublicId) = await _imagenService.SubirImagenAsync(productoDto.ImagenRuta, "productos");
            }

            // 3. Transacción en MySQL
            await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

            try
            {
                _mapper.Map(productoDto, producto);
                producto.Nombre = productoDto.Nombre.Trim();

                if (!string.IsNullOrEmpty(nuevaImagenPublicId))
                {
                    producto.ImagenRuta = nuevaImagenUrl;
                    producto.ImagenPublicId = nuevaImagenPublicId;
                }

                await _appDbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                // 4. Eliminar imagen anterior de Cloudinary solo si la transacción en BD fue exitosa
                if (!string.IsNullOrEmpty(nuevaImagenPublicId) && !string.IsNullOrEmpty(imagenAnteriorPublicId))
                {
                    await _imagenService.EliminarImagenAsync(imagenAnteriorPublicId);
                }

                // Recargar el nombre de la categoría por si cambió de CategoriaId
                await _appDbContext.Entry(producto).Reference(p => p.Categoria).LoadAsync();

                return _mapper.Map<ProductoReadDto>(producto);
            }
            catch
            {
                await transaction.RollbackAsync();

                if (!string.IsNullOrEmpty(nuevaImagenPublicId))
                {
                    await _imagenService.EliminarImagenAsync(nuevaImagenPublicId);
                }
                throw;
            }
        }
        public async Task EditarEstadoProducto(int id, bool nuevoEstado)
        {
            var producto = await ValidarExistenciaProducto(id);

            producto.Activo = nuevoEstado;
            await _appDbContext.SaveChangesAsync();
        }

        private async Task<Producto> ValidarExistenciaProducto(int productoId)
        {
            var producto = await _appDbContext.Productos
                .Include(p => p.Categoria)
                .Include(p => p.StocksSucursal)
                    .ThenInclude(s => s.Sucursal)
                .FirstOrDefaultAsync(p => p.Id == productoId);

            if (producto == null)
                throw new KeyNotFoundException($"La Categoria con el ID {productoId} No Existe");

            return producto;
        }

        private async Task ValidarNombreDeProducto(string nombre, int? idExcluir = null)
        {
            var nombreNormalizado = nombre.Trim().ToLower();

            var nombreExiste = await _appDbContext.Productos
                .AnyAsync(p => (!idExcluir.HasValue || p.Id != idExcluir.Value) &&
                               p.Nombre.ToLower() == nombreNormalizado);

            if (nombreExiste)
                throw new ArgumentException($"Ya existe un producto con el nombre '{nombre}'.");
        }
        private async Task ValidarCategoria(int categoriaId)
        {
            var categoriaExiste = await _appDbContext.Categorias
                .AnyAsync(c => c.Id == categoriaId && c.Activo);

            if (!categoriaExiste)
                throw new KeyNotFoundException($"No existe una categoría activa con ID {categoriaId}.");
        }
        private void ValidacionDeCostos(decimal costoAdquisicion, decimal precioDetal, decimal precioMayor)
        {
            if (precioDetal < costoAdquisicion || precioMayor < costoAdquisicion)
                throw new ArgumentException("Los precios de venta no pueden ser menores al costo de adquisición.");

            if (precioDetal < precioMayor)
                throw new ArgumentException("El precio al detal no puede ser menor al precio al por mayor.");
        }

        private async Task<List<Sucursal>> ValidarSucursales()
        {
            var sucursales = await _appDbContext.Sucursales.ToListAsync();

            if (sucursales.Count == 0)
                throw new InvalidOperationException("No hay sucursales registradas en el sistema para inicializar el stock.");

            return sucursales;
        }
    }
}
