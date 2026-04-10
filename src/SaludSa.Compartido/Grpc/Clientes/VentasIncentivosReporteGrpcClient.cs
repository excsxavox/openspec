using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;
using ClienteVentasIncentivosReporte = global::SaludSa.Compartido.Grpc.VentasIncentivosReporte.VentasIncentivosReporte.VentasIncentivosReporteClient;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC de resumen de incentivos para exportación.
/// </summary>
public sealed class VentasIncentivosReporteGrpcClient : IVentasIncentivosReporteGrpcClient
{
    /// <summary>Plazo máximo por RPC; evita esperas indefinidas si la URL de Ventas no responde.</summary>
    private static readonly TimeSpan PlazoMaximoConsultaVentasIncentivos = TimeSpan.FromMinutes(3);

    private readonly ClienteVentasIncentivosReporte _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el cliente.
    /// </summary>
    public VentasIncentivosReporteGrpcClient(
        ClienteVentasIncentivosReporte cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<ConsultarResumenIncentivosPuntosExportacionRespuesta> ConsultarResumenIncentivosPuntosParaExportacionAsync(
        ConsultarResumenIncentivosPuntosExportacionSolicitud solicitud,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoConsultaVentasIncentivos);
            return await _cliente.ConsultarResumenIncentivosPuntosParaExportacionAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al consultar resumen de incentivos para exportación", ex);
            throw new ErrorOperacionException("Error al consultar resumen de incentivos en Ventas (gRPC).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerDatosExportacionIncentivosPorAgenciaRespuesta> ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivoAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoConsultaVentasIncentivos);
            var solicitud = new ObtenerDatosExportacionIncentivosPorAgenciaSolicitud
            {
                SolicitudConsultaJson = solicitudConsultaJson ?? string.Empty
            };
            return await _cliente.ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivoAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener datos de exportación incentivos por agencia (flujo ejecutivo)", ex);
            throw new ErrorOperacionException("Error al obtener datos de incentivos por agencia en Ventas (gRPC).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ConsultarResumenIncentivosVentasMensualExportacionRespuesta> ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoConsultaVentasIncentivos);
            var solicitud = new ConsultarResumenIncentivosVentasMensualExportacionSolicitud
            {
                SolicitudConsultaJson = solicitudConsultaJson ?? string.Empty
            };
            return await _cliente.ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al consultar resumen incentivos ventas mensual para exportación", ex);
            throw new ErrorOperacionException("Error al consultar resumen de incentivos por ventas en Ventas (gRPC).", ex);
        }
    }
}
