using TecnologiaDigitalLK.API.Data;
using TecnologiaDigitalLK.API.DTOs.CierreCaja;
using TecnologiaDigitalLK.API.Modelos;
using Microsoft.EntityFrameworkCore;
using TecnologiaDigitalLK.API.Interfaces.Reportes;

namespace TecnologiaDigitalLK.API.Servicios.Reportes
{
    public class ReporteService : IReporteService
    {
        private readonly AppDbContext _appDbContext;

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
    }
}
