using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación de consulta de ventas con primera cuota CUB por rango de fechas de venta, agrupada por mes.
/// </summary>
public class VentasPeriodoServicio : IVentasPeriodoServicio
{
    private readonly IVentaRepositorio _ventaRepositorio;

    /// <summary>
    /// Inicializa el servicio con el repositorio de ventas.
    /// </summary>
    /// <param name="ventaRepositorio">Repositorio de ventas.</param>
    public VentasPeriodoServicio(IVentaRepositorio ventaRepositorio)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
    }

    /// <inheritdoc />
    public async Task<List<VentasPrimeraCuotaCubPorMesLectura>> ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        bool completarMesesVaciosEnRango = true,
        CancellationToken cancellationToken = default)
    {
        var filas = await _ventaRepositorio
            .ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                idCompania,
                idsLugar,
                fechaVentaDesde,
                fechaVentaHastaInclusive,
                cancellationToken)
            .ConfigureAwait(false);

        if (completarMesesVaciosEnRango)
        {
            return VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVentaCompletandoRango(
                filas,
                fechaVentaDesde,
                fechaVentaHastaInclusive);
        }

        return VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.AgruparPorMesCalendarioFechaVenta(filas);
    }
}
