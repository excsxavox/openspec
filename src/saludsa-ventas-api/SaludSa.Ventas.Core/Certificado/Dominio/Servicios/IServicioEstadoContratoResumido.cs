namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Información de estado resumido: código y descripción del catálogo ESTADOS_CONTRATO_RESUMIDO.
/// </summary>
public record EstadoResumidoInfo
{
    /// <summary>Código del detalle en ESTADOS_CONTRATO_RESUMIDO.</summary>
    public string Codigo { get; init; } = string.Empty;
    /// <summary>Descripción del detalle en ESTADOS_CONTRATO_RESUMIDO.</summary>
    public string Descripcion { get; init; } = string.Empty;
}

/// <summary>
/// Servicio para resolver IdCatEstado de venta a código y descripción del catálogo ESTADOS_CONTRATO_RESUMIDO.
/// Usa la relación ESTADOS_CONTRATO (IdCatalogoDetallePadre) con ESTADOS_CONTRATO_RESUMIDO (IdCatalogoDetalles).
/// </summary>
public interface IServicioEstadoContratoResumido
{
    /// <summary>
    /// Obtiene el código y la descripción del catálogo ESTADOS_CONTRATO_RESUMIDO para cada IdCatEstado de venta.
    /// Busca IdCatEstado en ESTADOS_CONTRATO, toma IdCatalogoDetallePadre y lo resuelve contra ESTADOS_CONTRATO_RESUMIDO.
    /// </summary>
    /// <param name="idsEstadoContrato">Ids o códigos de estado (IdCatEstado) de la tabla Ventas.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Diccionario IdCatEstado (clave tal cual) → Código y descripción del estado resumido.</returns>
    Task<IReadOnlyDictionary<string, EstadoResumidoInfo>> ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
        IEnumerable<string> idsEstadoContrato,
        CancellationToken cancellationToken = default);
}
