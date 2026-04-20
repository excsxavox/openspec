using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Exportación Excel ejecutiva de incentivos por ventas: libro con dos hojas (<c>consultar</c> y <c>consultar-total</c> desde Ventas vía gRPC),
/// cabecera alineada desde columna B, filtros sin <c>Id tenant</c> y <c>Id lugar</c> sustituido por zonificación legible.
/// </summary>
[Route("api/reportes/v1/incentivos-por-ventas")]
public sealed class IncentivosPorVentasExportacionControlador
    : IncentivosConsultaYTotalExportacionControladorBase<ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio>
{
    /// <summary>
    /// Inicializa el controlador de exportación por ventas.
    /// </summary>
    public IncentivosPorVentasExportacionControlador(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio exportarExcel,
        ILoggerPort loggerEventGrid)
        : base(
            clienteVentas,
            exportarExcel,
            loggerEventGrid,
            new ExportacionExcelConsultaYTotalOpciones(
                "IncentivosPorVentas",
                "Error al exportar incentivos por ventas"))
    {
    }

    /// <inheritdoc />
    protected override async Task<ExportacionIncentivosConsultaYTotalBundle> ConstruirBundleDesdeVentasAsync(
            string solicitudConsultaJson,
            Metadata? metadata,
            CancellationToken cancellationToken)
    {
        var d = await ClienteVentas
            .ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync(solicitudConsultaJson, metadata, cancellationToken)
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
