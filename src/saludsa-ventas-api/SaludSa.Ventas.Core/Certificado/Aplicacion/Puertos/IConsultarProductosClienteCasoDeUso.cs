using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar productos (planes/pólizas) de un cliente.
/// </summary>
public interface IConsultarProductosClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de productos del cliente.
    /// </summary>
    /// <param name="request">Request con número de identificación y/o idCliente y soloActivos.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con la lista de productos del cliente.</returns>
    Task<ConsultarProductosClienteResponse> EjecutarAsync(
        ConsultarProductosClienteRequest request,
        CancellationToken cancellationToken = default);
}
