using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Caso de uso para obtener la ficha de una venta (información producto, contratante, titular y facturación).
/// Se usa para rellenar InformacionProducto, InformacionContratante, InformacionTitular y DatosFacturacion del endpoint /info.
/// </summary>
public interface IObtenerFichaVentaClienteCasoDeUso
{
    /// <summary>
    /// Obtiene la información de producto, contratante, titular y facturación para la venta indicada o la primera completada del cliente.
    /// </summary>
    /// <param name="idCliente">ID del cliente.</param>
    /// <param name="idVenta">ID de la venta (opcional). Si es null, se usa la primera venta en estado COMPLETADO del cliente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Tupla con InformacionProductoDto, IInformacionContratanteDto, IInformacionTitularDto y DatosFacturacionDto (cualquiera puede ser null si no hay datos).</returns>
    Task<(InformacionProductoDto? Producto, IInformacionContratanteDto? Contratante, IInformacionTitularDto? Titular, DatosFacturacionDto? Facturacion)> EjecutarAsync(
        Guid idCliente,
        Guid? idVenta,
        CancellationToken cancellationToken = default);
}
