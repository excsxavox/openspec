using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Stub cuando no está configurada <c>gRPC:VentasUrl</c>. Permite arrancar la API; la exportación fallará con mensaje claro.
/// </summary>
public sealed class VentasIncentivosReporteGrpcClientStub : IVentasIncentivosReporteGrpcClient
{
    private const string Mensaje = "Cliente gRPC de Ventas no configurado. Defina gRPC:VentasUrl en appsettings (URL base del API de Ventas, HTTP/2).";

    /// <inheritdoc />
    public Task<ObtenerDatosExportacionIncentivosPorAgenciaRespuesta> ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivoAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);

    /// <inheritdoc />
    public Task<ConsultarResumenIncentivosVentasMensualExportacionRespuesta> ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
        string solicitudConsultaJson,
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);

    /// <inheritdoc />
    public Task<ConsultarIncentivoMisVentasParaExportacionRespuesta> ConsultarIncentivoMisVentasParaExportacionAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);

    /// <inheritdoc />
    public Task<ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);

    /// <inheritdoc />
    public Task<ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalRespuesta> ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync(
        string solicitudConsultaJson,
        Metadata? encabezadosOpcionales,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(Mensaje);
}
