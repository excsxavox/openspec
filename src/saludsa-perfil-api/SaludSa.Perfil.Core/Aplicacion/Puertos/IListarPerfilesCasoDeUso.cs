using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para listar perfiles con paginacion opcional.
/// </summary>
public interface IListarPerfilesCasoDeUso
{
    /// <summary>
    /// Lista perfiles aplicando filtros opcionales.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por compania.</param>
    /// <param name="ventas">Filtro opcional por componente ventas.</param>
    /// <param name="pagina">Pagina solicitada.</param>
    /// <param name="tamanoPagina">Tamano de pagina solicitado.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Respuesta de consulta paginada o sin paginacion.</returns>
    Task<RespuestaConsultaRepositorio<PerfilItemDto>> EjecutarAsync(
        Guid? idCompania = null,
        bool? ventas = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default);
}
