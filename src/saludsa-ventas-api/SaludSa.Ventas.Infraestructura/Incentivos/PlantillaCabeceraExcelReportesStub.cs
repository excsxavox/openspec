using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Puerto sin cliente gRPC de Reportes: fuerza cabecera local en la exportación.
/// </summary>
public sealed class PlantillaCabeceraExcelReportesStub : IPlantillaCabeceraExcelReportesPuerto
{
    /// <inheritdoc />
    public Task<PlantillaCabeceraExcelReportesResultado?> SolicitarPlantillaAsync(
        IReadOnlyList<PlantillaCabeceraExcelHojaDefinicion> hojas,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        IReadOnlyList<(string Etiqueta, string Valor)> filtrosVertical,
        bool layoutTipoDetalleInternacional,
        CancellationToken cancellationToken = default)
    {
        _ = hojas;
        _ = fechaDesde;
        _ = fechaHasta;
        _ = sponsorId;
        _ = filtrosVertical;
        _ = layoutTipoDetalleInternacional;
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<PlantillaCabeceraExcelReportesResultado?>(null);
    }
}
