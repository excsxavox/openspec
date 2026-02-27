using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar los servicios al cliente
/// </summary>
public class ConsultarServicioClienteCasoDeUso : IConsultarServicioClienteCasoDeUso
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCliente = "IdCliente";

    private readonly IServicioClienteRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio de servicios al cliente</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ConsultarServicioClienteCasoDeUso(
        IServicioClienteRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de servicios al cliente
    /// </summary>
    public async Task<ServiciosAsistenciaClienteResponse> EjecutarAsync(
        ConsultarServicioClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _repositorio.ConsultarAsync(
                request.IdCliente,
                request.ClientIdentification,
                request.AssistanceCompanyId,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar servicios al cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, request.IdCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }
}
