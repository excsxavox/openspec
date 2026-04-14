using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para consultas de ventas específicas del modelo de cálculo de incentivos.
/// Proporciona métodos para obtener cobros de primera cuota, ventas asociadas a esos cobros,
/// y documentos digitalizados dentro de un período.
/// </summary>
public interface IIncentivosVentasRepositorio
{
    /// <summary>
    /// Devuelve contratos con cobros registrados en el período especificado.
    /// Fuente: tabla de cobros de primera cuota.
    /// </summary>
    /// <param name="inicioFecha">Fecha de inicio inclusive del período.</param>
    /// <param name="finFechaExclusiva">Fecha de fin exclusiva del período.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Diccionario de IdContrato → fecha máxima de cobro dentro del período. Vacío si no hay cobros.</returns>
    Task<Dictionary<long, DateTime>> ObtenerContratosConCobrosEnPeriodoAsync(
        DateTime inicioFecha,
        DateTime finFechaExclusiva,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista ventas asociadas a los contratos especificados, filtradas por lugares y compañía.
    /// No aplica filtro de fecha de venta; incluye ventas de cualquier período.
    /// </summary>
    /// <param name="idsContrato">Identificadores de contrato a consultar; vacío devuelve lista vacía.</param>
    /// <param name="idsLugar">Lugares permitidos para filtrar; vacío devuelve lista vacía.</param>
    /// <param name="idCompania">Identificador de compañía (tenant).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de ventas que cumplen criterios; sin garantía de orden.</returns>
    Task<List<Venta>> ListarVentasPorContratosEnLugaresAsync(
        IReadOnlyCollection<long> idsContrato,
        IReadOnlyCollection<Guid> idsLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve subset de ventas que tienen al menos un documento con <c>CodigoDigitalizacion</c> y
    /// <c>FechaGeneracion</c> dentro del período (<c>FechaCreacion</c> del documento no se usa para el rango).
    /// </summary>
    /// <param name="idsVentas">Identificadores de venta a filtrar; vacío devuelve conjunto vacío.</param>
    /// <param name="inicioFecha">Fecha de inicio inclusive del período.</param>
    /// <param name="finFechaExclusiva">Fecha de fin exclusiva del período.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Subset de ventas digitalizadas en el período; sin garantía de orden.</returns>
    Task<HashSet<Guid>> ObtenerVentasConDigitalizacionEnPeriodoAsync(
        IReadOnlyCollection<Guid> idsVentas,
        DateTime inicioFecha,
        DateTime finFechaExclusiva,
        CancellationToken cancellationToken = default);
}
