using Microsoft.EntityFrameworkCore;
using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.Alertas;
using TecnologiaDigitalLK.API.DTOs.CierreCaja;
using TecnologiaDigitalLK.API.DTOs.Reportes;
using TecnologiaDigitalLK.API.Interfaces.Reportes;
using TecnologiaDigitalLK.API.Modelos;

namespace TecnologiaDigitalLK.API.Servicios.Reportes
{
    public class ReporteService : IReporteService
    {
        private readonly AppDbContext _appDbContext;
        private const int DiasBajaRotacion = 1;

        public ReporteService(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }
        public async Task<CierreDiarioReadDto> ObtenerCierreDiario(int sucursalId)
        {
            var sucursal = await ValidarSucursal(sucursalId);
            var (fechaHoyColombia, inicioUtc, finUtc) = ObtenerRangoDiaColombiaUtc();

            var ventasDelDia = await _appDbContext.Ventas
                .AsNoTracking()
                .Where(v => v.Activo &&
                            v.SucursalId == sucursalId &&
                            v.FechaHora >= inicioUtc &&
                            v.FechaHora < finUtc)
                .Select(v => new
                {
                    v.MetodoPagoId,
                    MetodoPagoNombre = v.MetodoPago != null ? v.MetodoPago.Nombre : "Sin especificar",
                    v.TotalVenta
                })
                .ToListAsync();

            var montosGastosDelDia = await _appDbContext.Gastos
                .AsNoTracking()
                .Where(g => g.Activo &&
                            g.SucursalId == sucursalId &&
                            g.FechaHora >= inicioUtc &&
                            g.FechaHora < finUtc)
                .Select(g => g.Monto)
                .ToListAsync();

            var desgloseIngresos = ventasDelDia
                .GroupBy(v => new { v.MetodoPagoId, v.MetodoPagoNombre })
                .Select(grupo => new DesgloseMetodoDePagoDto
                {
                    MetodoPagoId = grupo.Key.MetodoPagoId,
                    MetodoPagoNombre = grupo.Key.MetodoPagoNombre,
                    TotalIngresos = grupo.Sum(v => v.TotalVenta)
                })
                .ToList();

            var ingresosEfectivo = desgloseIngresos
                .FirstOrDefault(d => d.MetodoPagoNombre.Trim().Equals("Efectivo", StringComparison.OrdinalIgnoreCase))
                ?.TotalIngresos ?? 0;

            var totalGastos = montosGastosDelDia.Sum();

            return new CierreDiarioReadDto
            {
                FechaConsultada = fechaHoyColombia,
                SucursalId = sucursal.Id,
                SucursalNombre = sucursal.Nombre,
                CantidadVentas = ventasDelDia.Count,
                TotalIngresos = ventasDelDia.Sum(v => v.TotalVenta),
                CantidadGastos = montosGastosDelDia.Count,
                TotalGastos = totalGastos,
                IngresosEnEfectivo = ingresosEfectivo,
                EfectivoEsperadoEnCaja = ingresosEfectivo - totalGastos,
                DesgloseIngresosPorMetodoPago = desgloseIngresos
            };
        }

        public async Task<AlertasInventarioReadDto> ObtenerAlertasInventario(int sucursalId)
        {
            await ValidarSucursal(sucursalId);

            var stockCritico = await ObtenerProductosStockCritico(sucursalId);
            var bajaRotacion = await ObtenerProductosBajaRotacion(sucursalId);

            return new AlertasInventarioReadDto
            {
                SucursalId = sucursalId,
                DiasEvaluadosBajaRotacion = DiasBajaRotacion,
                TotalStockCritico = stockCritico.Count,
                TotalBajaRotacion = bajaRotacion.Count,
                StockCritico = stockCritico,
                BajaRotacion = bajaRotacion
            };
        }

        public async Task<BalanceGeneralDto> ObtenerBalanceGeneral(ReporteFinancieroFiltroDto filtro)
        {
            // Normalizamos el rango (si no envían fechas, quedan en null)
            DateTime? inicio = filtro.FechaInicio?.Date;
            DateTime? fin = filtro.FechaFin?.Date.AddDays(1).AddTicks(-1);

            // 1. Consultar Ventas del rango
            var ventas = await _appDbContext.Ventas
                .AsNoTracking()
                .Where(v => v.Activo &&
                            (!inicio.HasValue || v.FechaHora >= inicio.Value) &&
                            (!fin.HasValue || v.FechaHora <= fin.Value) &&
                            (!filtro.SucursalId.HasValue || v.SucursalId == filtro.SucursalId.Value) &&
                            (!filtro.MetodoPagoId.HasValue || v.MetodoPagoId == filtro.MetodoPagoId.Value))
                .Select(v => new
                {
                    Fecha = v.FechaHora.Date,
                    v.TotalVenta,
                    v.UtilidadNetaTotal
                })
                .ToListAsync();

            // 2. Consultar Gastos Operativos del rango
            var gastos = await _appDbContext.Gastos
                .AsNoTracking()
                .Where(g => g.Activo &&
                            (!inicio.HasValue || g.FechaHora >= inicio.Value) &&
                            (!fin.HasValue || g.FechaHora <= fin.Value) &&
                            (!filtro.SucursalId.HasValue || g.SucursalId == filtro.SucursalId.Value))
                .Select(g => new
                {
                    Fecha = g.FechaHora.Date,
                    g.Monto
                })
                .ToListAsync();

            // 3. Consultar Compras de Inventario del rango
            var totalCompras = await _appDbContext.Compras
                .AsNoTracking()
                .Where(c => c.Activo &&
                            (!inicio.HasValue || c.FechaCompra >= inicio.Value) &&
                            (!fin.HasValue || c.FechaCompra <= fin.Value) &&
                            (!filtro.SucursalId.HasValue || c.SucursalId == filtro.SucursalId.Value))
                .SumAsync(c => (decimal?)c.TotalCompra) ?? 0m;

            // 4. Calcular KPIs globales
            var ingresosBrutos = ventas.Sum(v => v.TotalVenta);
            var utilidadBruta = ventas.Sum(v => v.UtilidadNetaTotal);
            var gastosOperativos = gastos.Sum(g => g.Monto);

            // 5. Agrupar día por día para la gráfica (incluyendo días sin movimientos en 0)
            var ventasPorDia = ventas
                .GroupBy(v => v.Fecha)
                .ToDictionary(g => g.Key, g => new
                {
                    Ingresos = g.Sum(x => x.TotalVenta),
                    Utilidad = g.Sum(x => x.UtilidadNetaTotal)
                });

            var gastosPorDia = gastos
                .GroupBy(g => g.Fecha)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Monto));

            // Definimos el día inicial y final seguro (DateTime normal, no anulable) para el ciclo for
            var todasLasFechas = ventas.Select(v => v.Fecha)
                .Concat(gastos.Select(g => g.Fecha))
                .ToList();

            var hoyColombia = DateTime.UtcNow.AddHours(-5).Date;
            DateTime diaInicio = inicio ?? (todasLasFechas.Any() ? todasLasFechas.Min() : hoyColombia);
            DateTime diaFin = filtro.FechaFin?.Date ?? (todasLasFechas.Any() ? todasLasFechas.Max() : hoyColombia);

            var evolucionDiaria = new List<ResumenDiarioDto>();
            for (DateTime dia = diaInicio; dia <= diaFin; dia = dia.AddDays(1))
            {
                ventasPorDia.TryGetValue(dia, out var vDia);
                gastosPorDia.TryGetValue(dia, out var gDia);

                evolucionDiaria.Add(new ResumenDiarioDto
                {
                    Fecha = dia,
                    Ingresos = vDia?.Ingresos ?? 0m,
                    Utilidad = vDia?.Utilidad ?? 0m,
                    Gastos = gDia
                });
            }

            return new BalanceGeneralDto
            {
                IngresosBrutos = ingresosBrutos,
                UtilidadBrutaVentas = utilidadBruta,
                GastosOperativos = gastosOperativos,
                BalanceNeto = utilidadBruta - gastosOperativos,
                InversionCompras = totalCompras,
                CantidadVentas = ventas.Count,
                EvolucionDiaria = evolucionDiaria
            };
        }


        // --- MÉTODOS PRIVADOS ---

        private async Task<Sucursal> ValidarSucursal(int sucursalId)
        {
            var sucursal = await _appDbContext.Sucursales
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sucursalId && s.Activo);

            if (sucursal == null)
                throw new KeyNotFoundException($"La sucursal con ID {sucursalId} no existe o está inactiva.");

            return sucursal;
        }

        private static (DateTime FechaLocal, DateTime InicioUtc, DateTime FinUtc) ObtenerRangoDiaColombiaUtc(DateTime? fecha = null)
        {
            var fechaColombia = (fecha ?? DateTime.UtcNow.AddHours(-5)).Date;
            var inicioUtc = fechaColombia.AddHours(5);
            var finUtc = fechaColombia.AddDays(1).AddHours(5);

            return (fechaColombia, inicioUtc, finUtc);
        }

        private async Task<List<ProductoStockCriticoDto>> ObtenerProductosStockCritico(int sucursalId)
        {
            return await _appDbContext.StocksSucursal
                .AsNoTracking()
                .Where(inv => inv.SucursalId == sucursalId &&
                              inv.Producto != null &&
                              inv.Producto.Activo &&
                              inv.CantidadActual <= inv.Producto.StockMinimo)
                .OrderBy(inv => inv.CantidadActual)
                .Select(inv => new ProductoStockCriticoDto
                {
                    ProductoId = inv.ProductoId,
                    ProductoNombre = inv.Producto.Nombre,
                    CategoriaNombre = inv.Producto.Categoria != null ? inv.Producto.Categoria.Nombre : "Sin categoría",
                    CantidadActual = inv.CantidadActual,
                    StockMinimo = inv.Producto.StockMinimo
                })
                .ToListAsync();
        }

        private async Task<List<ProductoBajaRotacionDto>> ObtenerProductosBajaRotacion(int sucursalId)
        {
            var fechaCorteUtc = DateTime.UtcNow.AddDays(-DiasBajaRotacion);
            var hoyUtc = DateTime.UtcNow;

            var ultimasVentasPorProducto = await _appDbContext.DetallesVenta
                .AsNoTracking()
                .Where(dv => dv.Venta != null &&
                             dv.Venta.Activo &&
                             dv.Venta.SucursalId == sucursalId)
                .GroupBy(dv => dv.ProductoId)
                .Select(g => new
                {
                    ProductoId = g.Key,
                    UltimaVenta = g.Max(dv => dv.Venta!.FechaHora)
                })
                .ToDictionaryAsync(x => x.ProductoId, x => x.UltimaVenta);

            var productosConStock = await _appDbContext.StocksSucursal
                .AsNoTracking()
                .Where(inv => inv.SucursalId == sucursalId &&
                              inv.Producto != null &&
                              inv.Producto.Activo &&
                              inv.CantidadActual > 0)
                .Select(inv => new
                {
                    inv.ProductoId,
                    ProductoNombre = inv.Producto.Nombre,
                    CategoriaNombre = inv.Producto.Categoria != null ? inv.Producto.Categoria.Nombre : "Sin categoría",
                    inv.CantidadActual,
                    PrecioCompra = inv.Producto.CostoAdquisicion
                })
                .ToListAsync();

            return productosConStock
                .Where(p => !ultimasVentasPorProducto.ContainsKey(p.ProductoId) ||
                             ultimasVentasPorProducto[p.ProductoId] < fechaCorteUtc)
                .Select(p =>
                {
                    bool tieneVentasPrevias = ultimasVentasPorProducto.TryGetValue(p.ProductoId, out var ultimaFecha);

                    return new ProductoBajaRotacionDto
                    {
                        ProductoId = p.ProductoId,
                        ProductoNombre = p.ProductoNombre,
                        CategoriaNombre = p.CategoriaNombre,
                        CantidadActual = p.CantidadActual,
                        CapitalInmovilizado = p.CantidadActual * p.PrecioCompra,
                        UltimaFechaVenta = tieneVentasPrevias ? ultimaFecha.AddHours(-5) : null,
                        DiasSinVender = tieneVentasPrevias ? (int)(hoyUtc - ultimaFecha).TotalDays : null
                    };
                })
                .OrderByDescending(p => p.DiasSinVender ?? int.MaxValue)
                .ToList();
        }
    }
}
