using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para buscar clientes que aparecen como contratante O titular en ventas.
/// Busca por identificación, nombre completo o razón social con paginación opcional.
/// </summary>
public class BuscarClientePorContratanteTitularCasoDeUso : IBuscarClientePorContratanteTitularCasoDeUso
{
    private const string MensajeErrorBuscar = "Error al buscar clientes por contratante/titular";

    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso
    /// </summary>
    /// <param name="clienteRepositorio">Repositorio de clientes</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public BuscarClientePorContratanteTitularCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la búsqueda de clientes que aparecen como contratante O titular en ventas
    /// </summary>
    /// <param name="idCompania">ID de compañía del usuario (del token JWT)</param>
    /// <param name="busqueda">Texto de búsqueda: identificación, nombre o razón social</param>
    /// <param name="pagina">Número de página (opcional, para paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, para paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con lista de clientes encontrados, paginada o sin paginar</returns>
    public async Task<RespuestaConsultaRepositorio<ClienteSimpleDto>> EjecutarAsync(
        Guid idCompania,
        string? busqueda = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (idCompania == Guid.Empty)
            {
                throw new ValidacionDominioException("El IdCompania no puede ser vacío");
            }

            var filtros = ConstruirFiltros(idCompania, busqueda);

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                return await ConsultarConPaginacionAsync(filtros, pagina.Value, tamanoPagina.Value, cancellationToken);
            }

            return await ConsultarSinPaginacionAsync(filtros, cancellationToken);
        }
        catch (ValidacionDominioException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorBuscar, ex);
            throw new ErrorOperacionException($"{MensajeErrorBuscar}: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Construye los filtros para la consulta
    /// </summary>
    private static ConsultarClientesFiltros ConstruirFiltros(Guid idCompania, string? busqueda)
    {
        return new ConsultarClientesFiltros(
            IdCompania: idCompania,
            TextoBusquedaCombinada: string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim(),
            SoloConClienteEnVentas: true);
    }

    /// <summary>
    /// Ejecuta consulta paginada y mapea resultados
    /// </summary>
    private async Task<RespuestaConsultaRepositorio<ClienteSimpleDto>> ConsultarConPaginacionAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var (clientes, totalRegistros) = await _clienteRepositorio.ConsultarConIntervinienteAsync(
            filtros,
            pagina,
            tamanoPagina,
            cancellationToken);

        var clientesDto = clientes.Select(MapearClienteADto).ToList();

        return RespuestaConsultaRepositorio<ClienteSimpleDto>.ConPaginacion(
            datos: clientesDto,
            totalRegistros: totalRegistros,
            pagina: pagina,
            tamanoPagina: tamanoPagina);
    }

    /// <summary>
    /// Ejecuta consulta sin paginación y mapea resultados
    /// </summary>
    private async Task<RespuestaConsultaRepositorio<ClienteSimpleDto>> ConsultarSinPaginacionAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken)
    {
        var clientes = await _clienteRepositorio.ConsultarTodosConIntervinienteAsync(
            filtros,
            cancellationToken);

        var clientesDto = clientes.Select(MapearClienteADto).ToList();

        return RespuestaConsultaRepositorio<ClienteSimpleDto>.SinPaginacion(clientesDto);
    }

    /// <summary>
    /// Mapea una entidad Cliente a ClienteSimpleDto
    /// </summary>
    private static ClienteSimpleDto MapearClienteADto(Entidades.Cliente cliente)
    {
        var nombreCompleto = IntervinienteNombreHelper.ConstruirNombreCompleto(cliente.Interviniente);

        return new ClienteSimpleDto(
            IdClientes: cliente.IdClientes,
            NombreCompleto: nombreCompleto,
            NumeroIdentificacion: cliente.Interviniente?.NumeroIdentificacion);
    }
}
