using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Base para exportación Excel «consultar + consultar-total» vía gRPC a Ventas (misma forma en puntos y ventas).
/// </summary>
/// <typeparam name="TServicioExcel">Servicio de infraestructura que implementa <c>ExportarAsync</c> con el contrato común.</typeparam>
public abstract class IncentivosConsultaYTotalExportacionControladorBase<TServicioExcel> : ControllerBase
{
    /// <summary>Cliente gRPC hacia Ventas.</summary>
    protected readonly IVentasIncentivosReporteGrpcClient ClienteVentas;

    /// <summary>Servicio que materializa el libro Excel.</summary>
    protected readonly TServicioExcel ServicioExcel;

    /// <summary>Logger para errores de exportación.</summary>
    protected readonly ILoggerPort LoggerEventGrid;

    /// <summary>
    /// Inicializa dependencias comunes de exportación.
    /// </summary>
    /// <param name="clienteVentas">Cliente gRPC.</param>
    /// <param name="servicioExcel">Servicio de exportación.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    protected IncentivosConsultaYTotalExportacionControladorBase(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        TServicioExcel servicioExcel,
        ILoggerPort loggerEventGrid)
    {
        ClienteVentas = clienteVentas ?? throw new ArgumentNullException(nameof(clienteVentas));
        ServicioExcel = servicioExcel ?? throw new ArgumentNullException(nameof(servicioExcel));
        LoggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }
}
