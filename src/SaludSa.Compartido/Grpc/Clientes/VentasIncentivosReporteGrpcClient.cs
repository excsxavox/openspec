using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Incentivos;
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

    /// <summary>
    /// Plazo para RPC que arma datos de exportación Excel (consultar + consultar-total en una sola llamada);
    /// puede superar el de consultas ligeras por el volumen de datos y dos pasadas de negocio.
    /// </summary>
    private static readonly TimeSpan PlazoMaximoExportacionConsultaYTotalVentasIncentivos = TimeSpan.FromMinutes(10);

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
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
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
            IncentivosExportacionPerfilesGrpcMapeador.AsignarAReporte(perfiles, solicitud);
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

    /// <inheritdoc />
    public async Task<ConsultarIncentivoMisVentasParaExportacionRespuesta> ConsultarIncentivoMisVentasParaExportacionAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoConsultaVentasIncentivos);
            var solicitud = new ConsultarIncentivoMisVentasParaExportacionSolicitud
            {
                SolicitudConsultaJson = solicitudConsultaJson ?? string.Empty
            };
            return await _cliente.ConsultarIncentivoMisVentasParaExportacionAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al consultar incentivo mis ventas para exportación", ex);
            throw new ErrorOperacionException("Error al consultar incentivo mis ventas en Ventas (gRPC).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoExportacionConsultaYTotalVentasIncentivos);
            var solicitud = new ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalSolicitud
            {
                SolicitudConsultaJson = solicitudConsultaJson ?? string.Empty
            };
            return await _cliente.ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener datos exportación incentivos por puntos (consultar + total)", ex);
            throw new ErrorOperacionException("Error al obtener incentivos por puntos en Ventas (gRPC).", ex);
        }
    }

    /// <inheritdoc />
    public async Task<ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deadline = DateTime.UtcNow.Add(PlazoMaximoExportacionConsultaYTotalVentasIncentivos);
            var solicitud = new ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalSolicitud
            {
                SolicitudConsultaJson = solicitudConsultaJson ?? string.Empty
            };
            return await _cliente.ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync(
                solicitud,
                encabezadosOpcionales,
                deadline: deadline,
                cancellationToken).ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener datos exportación incentivos por ventas (consultar + total)", ex);
            throw new ErrorOperacionException("Error al obtener incentivos por ventas en Ventas (gRPC).", ex);
        }
    }
}
