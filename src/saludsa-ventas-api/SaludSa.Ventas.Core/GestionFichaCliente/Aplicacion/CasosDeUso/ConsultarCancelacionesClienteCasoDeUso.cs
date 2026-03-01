using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar las cancelaciones de contrato de un cliente
/// </summary>
public class ConsultarCancelacionesClienteCasoDeUso : IConsultarCancelacionesClienteCasoDeUso
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCliente = "IdCliente";

    private readonly ICancelacionesClienteRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio de cancelaciones</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ConsultarCancelacionesClienteCasoDeUso(
        ICancelacionesClienteRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de cancelaciones del cliente
    /// </summary>
    public async Task<ConsultarCancelacionesClienteResponse> EjecutarAsync(
        ConsultarCancelacionesClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cancelaciones = await _repositorio.ConsultarPorIdClienteAsync(
                request.IdCliente,
                cancellationToken);

            return new ConsultarCancelacionesClienteResponse(cancelaciones);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar cancelaciones del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, request.IdCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar cancelaciones del cliente", ex);
        }
    }
}
