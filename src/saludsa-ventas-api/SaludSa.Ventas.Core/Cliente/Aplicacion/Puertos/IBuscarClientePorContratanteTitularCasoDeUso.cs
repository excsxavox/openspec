using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para buscar clientes que aparecen como contratante O titular en ventas.
/// Soporta búsqueda por identificación, nombre completo o razón social con paginación opcional.
/// </summary>
public interface IBuscarClientePorContratanteTitularCasoDeUso
{
    /// <summary>
    /// Ejecuta la búsqueda de clientes por contratante/titular en ventas
    /// </summary>
    /// <param name="idCompania">ID de compañía del usuario (del token JWT)</param>
    /// <param name="busqueda">Texto de búsqueda: identificación, nombre o razón social</param>
    /// <param name="pagina">Número de página (opcional, para paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, para paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con lista de clientes encontrados, paginada o sin paginar</returns>
    Task<RespuestaConsultaRepositorio<ClienteSimpleDto>> EjecutarAsync(
        Guid idCompania,
        string? busqueda = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default);
}
