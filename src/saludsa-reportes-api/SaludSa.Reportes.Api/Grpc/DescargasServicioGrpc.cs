using System.Globalization;
using Grpc.Core;
using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Descargas;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Descargas de Reportes.
/// Permite a otros microservicios (ej. Ventas) generar nombres de archivo y registrar descargas en la tabla DescargasReportes.
/// </summary>
public class DescargasServicioGrpc : DescargasGrpc.DescargasGrpcBase
{
    private readonly IRegistradorAuditoriaExportacion _registradorAuditoria;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio gRPC de descargas.
    /// </summary>
    public DescargasServicioGrpc(
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ILoggerPort logger)
    {
        _registradorAuditoria = registradorAuditoria ?? throw new ArgumentNullException(nameof(registradorAuditoria));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public override async Task<GenerarNombreDescargaRespuesta> GenerarNombreArchivoYRegistrar(
        GenerarNombreDescargaSolicitud request,
        ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.TipoReporte))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "tipo_reporte es requerido"));
        }

        if (string.IsNullOrWhiteSpace(request.Usuario))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "usuario es requerido"));
        }

        DateTime? fechaDesde = null;
        DateTime? fechaHasta = null;

        if (!string.IsNullOrWhiteSpace(request.FechaDesdeFiltro) &&
            DateTime.TryParse(request.FechaDesdeFiltro, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fd))
        {
            fechaDesde = fd;
        }

        if (!string.IsNullOrWhiteSpace(request.FechaHastaFiltro) &&
            DateTime.TryParse(request.FechaHastaFiltro, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fh))
        {
            fechaHasta = fh;
        }

        try
        {
            var nombreArchivo = await _registradorAuditoria.GenerarNombreArchivoParaDescargaExternaAsync(
                request.TipoReporte,
                request.NombreSponsor ?? "General",
                request.Usuario,
                fechaDesde,
                fechaHasta,
                context.CancellationToken);

            return new GenerarNombreDescargaRespuesta
            {
                NombreArchivo = nombreArchivo
            };
        }
        catch (InvalidOperationException ex)
        {
            _logger.Warning(
                "No se pudo generar nombre de archivo para descarga externa",
                new Dictionary<string, string>
                {
                    { "TipoReporte", request.TipoReporte },
                    { "Error", ex.Message }
                });
            throw new RpcException(new Status(StatusCode.FailedPrecondition, ex.Message));
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al generar nombre de archivo y registrar descarga",
                ex,
                new Dictionary<string, string>
                {
                    { "TipoReporte", request.TipoReporte },
                    { "Usuario", request.Usuario }
                });
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }
}
