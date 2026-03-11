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

    /// <summary>
    /// Ejecuta la consulta por cédula: busca todos los intervinientes con esa cédula y devuelve una entrada por cada cliente encontrado (IdCliente + info base).
    /// </summary>
    /// <param name="numeroIdentificacion">Cédula del interviniente.</param>
    /// <param name="request">Request con IncluirOpcionesSelects, IdSponsor, IdVenta, Rol.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de (IdCliente, ConsultarInfoClienteResponse), una por cada cliente con esa cédula.</returns>
    Task<List<ConsultarInfoClientePorCedulaItem>> EjecutarPorCedulaAsync(
        string numeroIdentificacion,
        ConsultarInfoClienteRequest request,
        CancellationToken cancellationToken = default);
}
