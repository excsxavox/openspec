namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio que resuelve IDs de catálogo a nombres legibles usando el API de Catálogos (gRPC).
/// Los IDs enviados por el frontend (ej: "1", "2", "10") se buscan en IdCatalogoDetalles, Codigo, Orden o CodigoAffinity.
/// </summary>
public interface IResolverNombresCatalogoServicio
{
    /// <summary>
    /// Resuelve IDs de detalle de catálogo a sus valores (nombres) para mostrar en Excel.
    /// </summary>
    /// <param name="codigoCatalogo">Código del catálogo maestro (ej: GRUPO_ESTADO, TIPO_TRANSACCION).</param>
    /// <param name="idsComoString">IDs separados por coma (ej: "1,2" o "10,14,8"). Pueden ser IdCatalogoDetalles (Guid), Codigo, Orden o CodigoAffinity.</param>
    /// <param name="idEmpresa">ID de empresa opcional para catálogos por compañía.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombres resueltos separados por coma, o el valor original si no se puede resolver.</returns>
    Task<string?> ResolverNombresDesdeCatalogoAsync(
        string codigoCatalogo,
        string idsComoString,
        Guid? idEmpresa = null,
        CancellationToken cancellationToken = default);
}
