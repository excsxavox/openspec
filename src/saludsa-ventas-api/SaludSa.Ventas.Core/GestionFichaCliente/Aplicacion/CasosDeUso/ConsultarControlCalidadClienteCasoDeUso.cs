using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar los controles de calidad de un cliente
/// </summary>
public class ConsultarControlCalidadClienteCasoDeUso : IConsultarControlCalidadClienteCasoDeUso
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCliente = "IdCliente";

    private readonly IControlCalidadClienteRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio de controles de calidad</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ConsultarControlCalidadClienteCasoDeUso(
        IControlCalidadClienteRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de controles de calidad del cliente
    /// </summary>
    public async Task<ConsultarControlCalidadClienteResponse> EjecutarAsync(
        ConsultarControlCalidadClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var controles = await _repositorio.ConsultarPorIdClienteAsync(
                request.IdCliente,
                cancellationToken);

            return new ConsultarControlCalidadClienteResponse(controles);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar controles de calidad del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, request.IdCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar controles de calidad del cliente", ex);
        }
    }
}
