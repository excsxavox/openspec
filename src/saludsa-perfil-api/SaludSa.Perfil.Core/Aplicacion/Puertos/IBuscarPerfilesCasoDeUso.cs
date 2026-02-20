using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Contratos;

namespace SaludSa.Perfil.Core.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para buscar perfiles con filtros avanzados.
/// </summary>
public interface IBuscarPerfilesCasoDeUso
{
    /// <summary>
    /// Busca perfiles aplicando filtros de nombre y estado.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por compania.</param>
    /// <param name="nombre">Filtro opcional por nombre.</param>
    /// <param name="esActivo">Filtro opcional por estado activo.</param>
    /// <param name="pagina">Pagina solicitada.</param>
    /// <param name="tamanoPagina">Tamano de pagina solicitado.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Respuesta de consulta paginada o sin paginacion.</returns>
    Task<RespuestaConsultaRepositorio<PerfilItemDto>> EjecutarAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default);
}
