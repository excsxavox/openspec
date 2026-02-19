using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para buscar perfiles del sistema con filtros avanzados (nombre y estado activo) y paginación opcional
/// </summary>
public class BuscarPerfilesCasoDeUso : IBuscarPerfilesCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public BuscarPerfilesCasoDeUso(
        IRepositorioPerfil repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la búsqueda de perfiles con filtros avanzados. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    public async Task<RespuestaConsultaRepositorio<PerfilItemDto>> EjecutarAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            RespuestaConsultaRepositorio<PerfilItemDto> respuestaRepositorio;

            // Determinar si es consulta paginada o no
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.BuscarPerfilesAsync(
                    idCompania,
                    nombre,
                    esActivo,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );
            }
            else
            {
                var datos = await _repositorio.BuscarTodosLosPerfilesAsync(idCompania, nombre, esActivo, cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(datos);
            }

            // Retornar la respuesta del repositorio encapsulada
            // El helper en el controlador construirá la respuesta API apropiada
            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al buscar perfiles", ex);
            throw new ErrorOperacionException("Error al buscar perfiles del sistema", ex);
        }
    }
}

