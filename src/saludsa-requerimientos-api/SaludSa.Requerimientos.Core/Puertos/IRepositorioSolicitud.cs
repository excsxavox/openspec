using SaludSa.Requerimientos.Core.Dominio.Entidades;

namespace SaludSa.Requerimientos.Core.Puertos;

/// <summary>
/// Puerto para operaciones de repositorio relacionadas con Solicitud
/// </summary>
public interface IRepositorioSolicitud
{
    /// <summary>
    /// Crea una nueva solicitud con sus teléfonos de contacto relacionados
    /// </summary>
    /// <param name="solicitud">Solicitud a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Solicitud creada</returns>
    Task<Solicitud> CrearAsync(
        Solicitud solicitud,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta requerimientos con los filtros especificados (paginado)
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Número de página (inicia en 1)</param>
    /// <param name="tamanoPagina">Tamaño de página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de requerimientos y total de registros</returns>
    Task<(List<Solicitud> Datos, int TotalRegistros)> ConsultarRequerimientosAsync(
        Aplicacion.Contratos.ConsultarRequerimientosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta requerimientos con los filtros especificados (sin paginación)
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista completa de requerimientos</returns>
    Task<List<Solicitud>> ConsultarRequerimientosSinPaginacionAsync(
        Aplicacion.Contratos.ConsultarRequerimientosRequest request,
        CancellationToken cancellationToken = default);
}
