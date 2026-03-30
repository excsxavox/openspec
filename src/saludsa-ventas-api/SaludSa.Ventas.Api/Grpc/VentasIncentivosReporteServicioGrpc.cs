using System.Globalization;
using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// Servidor gRPC: expone el resumen de incentivos para exportación (sin paginación), misma lógica que el POST HTTP resumen-incentivos/consultar.
/// Sin <c>[Authorize]</c>: consumo previsto desde API Reportes en red interna (mismo criterio que otros gRPC de integración).
/// </summary>
public sealed class VentasIncentivosReporteServicioGrpc
    : global::SaludSa.Compartido.Grpc.VentasIncentivosReporte.VentasIncentivosReporte.VentasIncentivosReporteBase
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IConsultarReporteIncentivosCasoDeUso _consultarReporteIncentivosCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio gRPC de reporte de incentivos.
    /// </summary>
    public VentasIncentivosReporteServicioGrpc(
        IConsultarReporteIncentivosCasoDeUso consultarReporteIncentivosCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _consultarReporteIncentivosCasoDeUso = consultarReporteIncentivosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarReporteIncentivosCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public override async Task<ConsultarResumenInternacionalExportacionRespuesta> ConsultarResumenInternacionalParaExportacion(
        ConsultarResumenInternacionalExportacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var companiaId = request.CompaniaId?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(companiaId))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "compania_id es requerido."));

            var codigoIncentivo = request.CodigoIncentivo?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(codigoIncentivo))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "codigo_incentivo es requerido."));

            var contexto = new ContextoReporteIncentivosDto
            {
                FechaInicio = ParseFechaOpcional(request.FechaInicioIso),
                FechaFin = ParseFechaOpcional(request.FechaFinIso),
                IdCompania = companiaId,
                IdTenant = string.IsNullOrWhiteSpace(request.IdTenant) ? null : request.IdTenant.Trim(),
                CodigoPerfil = string.IsNullOrWhiteSpace(request.CodigoPerfil) ? null : request.CodigoPerfil.Trim(),
                IdLugar = request.IdLugar.Count > 0 ? request.IdLugar.ToList() : null,
                Vendedores = request.Vendedores.Count > 0 ? request.Vendedores.ToList() : null,
                Gerentes = request.Gerentes.Count > 0 ? request.Gerentes.ToList() : null,
                Pagina = null,
                TamanoPagina = null
            };

            var resultado = await _consultarReporteIncentivosCasoDeUso
                .EjecutarAsync(companiaId, codigoIncentivo, contexto, context.CancellationToken)
                .ConfigureAwait(false);

            var datosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJson);
            return new ConsultarResumenInternacionalExportacionRespuesta { DatosJson = datosJson };
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error("gRPC resumen incentivos exportación: no autorizado", ex);
            throw new RpcException(new Status(StatusCode.PermissionDenied, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error("gRPC resumen incentivos exportación: validación", ex);
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("gRPC resumen incentivos exportación", ex);
            throw new RpcException(new Status(StatusCode.Internal, "Error al consultar resumen de incentivos."));
        }
    }

    private static DateTime? ParseFechaOpcional(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso))
            return null;
        if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            return dt;
        return null;
    }
}
