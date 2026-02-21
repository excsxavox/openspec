using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar el listado de clientes con información resumida.
/// </summary>
public interface IConsultarClientesListadoCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de listado de clientes.
    /// </summary>
    /// <param name="request">Request con paginación y filtros.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con la lista paginada de clientes.</returns>
    Task<ConsultarClientesListadoResponse> EjecutarAsync(
        ConsultarClientesListadoRequest request,
        CancellationToken cancellationToken = default);
}
