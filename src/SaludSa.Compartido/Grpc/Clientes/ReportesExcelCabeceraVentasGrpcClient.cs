using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.ReportesExcelCabeceraVentas;
using SaludSa.Compartido.Logging.Abstractions;
using ClienteReportesCabeceraVentas = global::SaludSa.Compartido.Grpc.ReportesExcelCabeceraVentas.ReportesExcelCabeceraVentasGrpc.ReportesExcelCabeceraVentasGrpcClient;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC de cabeceras Excel de Reportes para Ventas.
/// </summary>
public sealed class ReportesExcelCabeceraVentasGrpcClient : IReportesExcelCabeceraVentasGrpcClient
{
    private static readonly TimeSpan PlazoMaximoGeneracionCabecera = TimeSpan.FromMinutes(3);

    private readonly ClienteReportesCabeceraVentas _cliente;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el cliente.
    /// </summary>
    public ReportesExcelCabeceraVentasGrpcClient(
        ClienteReportesCabeceraVentas cliente,
        ILoggerPort logger)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<GenerarLibroCabecerasRespuesta> GenerarLibroConCabecerasAsync(
        GenerarLibroCabecerasSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoGeneracionCabecera);
            return await _cliente.GenerarLibroConCabecerasAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _logger.Error("Error gRPC al generar libro Excel con cabecera de Reportes", ex);
            throw new ErrorOperacionException("Error al generar la cabecera del Excel en Reportes (gRPC).", ex);
        }
    }
}
