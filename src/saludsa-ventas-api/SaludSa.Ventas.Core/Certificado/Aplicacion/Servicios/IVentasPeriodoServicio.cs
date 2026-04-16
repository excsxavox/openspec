using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Consultas por rango de <c>FechaVenta</c> agrupadas por mes: unión con CUB primera cuota o solo ventas con <c>IdContratoAffinity</c> (sin CUB), según el método.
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
    /// <param name="idVendedor">Si tiene valor distinto de <see cref="Guid.Empty"/>, restringe ventas a ese vendedor (delegado al repositorio).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista ordenada por mes; cada elemento incluye <see cref="VentasPrimeraCuotaCubPorMesLectura.Filas"/> y <see cref="VentasPrimeraCuotaCubPorMesLectura.Cantidad"/>.</returns>
    Task<List<VentasPrimeraCuotaCubPorMesLectura>> ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        bool completarMesesVaciosEnRango = true,
        Guid? idVendedor = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ventas completadas con <c>IdContratoAffinity</c> en el rango de fecha de venta, agrupadas por mes (sin CUB).
    /// Opcionalmente completa meses sin datos en el rango como en <see cref="ObtenerVentasPrimeraCuotaCubAgrupadasPorMesAsync"/>.
    /// Si <paramref name="idVendedor"/> está informado y no es <see cref="Guid.Empty"/>, restringe a ese vendedor.
    /// </summary>
    Task<List<VentasPrimeraCuotaCubPorMesLectura>> ObtenerVentasCompletadasConContratoAffinityAgrupadasPorMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        bool completarMesesVaciosEnRango = true,
        Guid? idVendedor = null,
        CancellationToken cancellationToken = default);
}
