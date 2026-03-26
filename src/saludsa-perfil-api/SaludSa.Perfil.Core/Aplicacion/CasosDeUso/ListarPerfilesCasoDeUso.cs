using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Constantes;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para listar perfiles del sistema con paginación opcional
/// </summary>
public class ListarPerfilesCasoDeUso : IListarPerfilesCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly IServicioMenuExterno _servicioMenu;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="servicioMenu">Servicio externo para obtener información de componentes de menú</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ListarPerfilesCasoDeUso(
        IRepositorioPerfil repositorio,
        IServicioMenuExterno servicioMenu,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _servicioMenu = servicioMenu ?? throw new ArgumentNullException(nameof(servicioMenu));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de perfiles. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="ventas">Filtro opcional por ventas. Si es true, solo retorna perfiles que tengan el componente VENTAS habilitado</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    public virtual async Task<RespuestaConsultaRepositorio<PerfilItemDto>> EjecutarAsync(
        Guid? idCompania = null,
        bool? ventas = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Guid? idComponenteUI = null;

            // Si el filtro de ventas está activado, obtener el ID del componente VENTAS
            if (ventas == true)
            {
                var componenteVentas = await _servicioMenu.ObtenerComponentePorCodigoAsync(
                    CodigosComponenteUI.VENTAS,
                    cancellationToken);

                if (componenteVentas != null)
                {
                    idComponenteUI = componenteVentas.Id;
                }
            }

            RespuestaConsultaRepositorio<PerfilItemDto> respuestaRepositorio;

            // Determinar si es consulta paginada o no
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, totalRegistros) = await _repositorio.ConsultarPerfilesAsync(
                    idCompania,
                    idComponenteUI,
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
                var datos = await _repositorio.ConsultarTodosLosPerfilesAsync(
                    idCompania,
                    idComponenteUI,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(datos);
            }

            // Retornar la respuesta del repositorio encapsulada
            // El helper en el controlador construirá la respuesta API apropiada
            return respuestaRepositorio;
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error("Error al consultar perfiles", ex);
            throw new ErrorOperacionException("Error al consultar los perfiles del sistema", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar perfiles", ex);
            throw new ErrorOperacionException("Error inesperado al consultar los perfiles del sistema", ex);
        }
    }
}

