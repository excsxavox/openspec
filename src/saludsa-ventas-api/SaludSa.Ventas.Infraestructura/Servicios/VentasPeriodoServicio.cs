using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación de consultas por periodo: ventas con CUB primera cuota o ventas completadas con contrato Affinity por mes.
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
        Guid? idVendedor = null,
        CancellationToken cancellationToken = default)
    {
        var porMes = await _ventaRepositorio
            .ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                idCompania,
                idsLugar,
                fechaVentaDesde,
                fechaVentaHastaInclusive,
                idVendedor,
                cancellationToken)
            .ConfigureAwait(false);

        if (completarMesesVaciosEnRango)
        {
            return VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.CompletarRangoMesesVacios(
                porMes,
                fechaVentaDesde,
                fechaVentaHastaInclusive);
        }

        return porMes;
    }

    /// <inheritdoc />
    public async Task<List<VentasPrimeraCuotaCubPorMesLectura>> ObtenerVentasCompletadasConContratoAffinityAgrupadasPorMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        bool completarMesesVaciosEnRango = true,
        Guid? idVendedor = null,
        CancellationToken cancellationToken = default)
    {
        var porMes = await _ventaRepositorio
            .AgruparVentasCompletadasConContratoAffinityPorRangoFechaVentaAsync(
                idCompania,
                idsLugar,
                fechaVentaDesde,
                fechaVentaHastaInclusive,
                idVendedor,
                cancellationToken)
            .ConfigureAwait(false);

        if (completarMesesVaciosEnRango)
        {
            return VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper.CompletarRangoMesesVacios(
                porMes,
                fechaVentaDesde,
                fechaVentaHastaInclusive);
        }

        return porMes;
    }
}
