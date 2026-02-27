using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar los siniestros de un cliente
/// </summary>
public class ConsultarSiniestrosClienteCasoDeUso : IConsultarSiniestrosClienteCasoDeUso
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCliente = "IdCliente";

    private readonly ISiniestrosClienteRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio de siniestros</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ConsultarSiniestrosClienteCasoDeUso(
        ISiniestrosClienteRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de siniestros del cliente
    /// </summary>
    public async Task<ConsultarSiniestrosClienteResponse> EjecutarAsync(
        ConsultarSiniestrosClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var siniestros = await _repositorio.ConsultarPorIdClienteAsync(
                request.IdCliente,
                cancellationToken);

            return new ConsultarSiniestrosClienteResponse(siniestros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar siniestros del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, request.IdCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }
}
