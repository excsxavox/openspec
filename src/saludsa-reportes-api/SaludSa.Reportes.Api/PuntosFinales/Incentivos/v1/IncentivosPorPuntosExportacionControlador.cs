using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Exportación Excel ejecutiva de incentivos por puntos: combina en un libro la data de <c>consultar</c> y <c>consultar-total</c> de Ventas (vía gRPC).
/// </summary>
[Route("api/reportes/v1/incentivos-por-puntos")]
public sealed class IncentivosPorPuntosExportacionControlador
    : IncentivosConsultaYTotalExportacionControladorBase<ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio>
{
    /// <summary>
    /// Inicializa el controlador de exportación por puntos.
    /// </summary>
    public IncentivosPorPuntosExportacionControlador(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio exportarExcel,
        ILoggerPort loggerEventGrid)
        : base(
            clienteVentas,
            exportarExcel,
            loggerEventGrid,
            new ExportacionExcelConsultaYTotalOpciones(
                "IncentivosPorPuntos",
                "Error al exportar incentivos por puntos"))
    {
    }

    /// <inheritdoc />
    protected override async Task<ExportacionIncentivosConsultaYTotalBundle> ConstruirBundleDesdeVentasAsync(
            string solicitudConsultaJson,
            Metadata? metadata,
            CancellationToken cancellationToken)
    {
        var d = await ClienteVentas
            .ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(solicitudConsultaJson, metadata, cancellationToken)
            .ConfigureAwait(false);
        return new ExportacionIncentivosConsultaYTotalBundle(
            d.DatosConsultarJson,
            d.DatosTotalJson,
            d.FiltrosJson,
            d.FechaDesdeIso,
            d.FechaHastaIso,
            d.SponsorId);
    }
}
