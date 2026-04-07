using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Consulta ventas completadas con fila en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> en un rango de <c>FechaVenta</c>
/// y opcionalmente agrupa el resultado por mes calendario (helper <c>VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper</c>).
/// </summary>
public interface IVentasPeriodoServicio
{
    /// <summary>
    /// Ejecuta la consulta ventas + CUB (agrupación por mes de <see cref="VentaConPrimeraCuotaCubPorRangoLectura.FechaVenta"/> en el repositorio) y opcionalmente completa meses sin datos en el rango.
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idsLugar">Si tiene elementos, filtra por lugar; null o vacío no filtra por lugar.</param>
    /// <param name="fechaVentaDesde">Inicio inclusivo del rango (parte fecha).</param>
    /// <param name="fechaVentaHastaInclusive">Fin inclusivo del rango (parte fecha).</param>
    /// <param name="completarMesesVaciosEnRango">Si es <c>true</c>, incluye todos los meses entre desde y hasta con listas vacías y cantidad 0.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista ordenada por mes; cada elemento incluye <see cref="VentasPrimeraCuotaCubPorMesLectura.Filas"/> y <see cref="VentasPrimeraCuotaCubPorMesLectura.Cantidad"/>.</returns>
    Task<List<VentasPrimeraCuotaCubPorMesLectura>> ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        bool completarMesesVaciosEnRango = true,
        CancellationToken cancellationToken = default);
}
