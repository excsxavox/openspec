using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar información completa del cliente.
/// </summary>
public interface IConsultarInfoClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de información del cliente.
    /// </summary>
    /// <param name="request">Request con número de identificación y/o idCliente e incluirOpcionesSelects.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con la información completa del cliente.</returns>
    Task<ConsultarInfoClienteResponse> EjecutarAsync(
        ConsultarInfoClienteRequest request,
        CancellationToken cancellationToken = default);
}
