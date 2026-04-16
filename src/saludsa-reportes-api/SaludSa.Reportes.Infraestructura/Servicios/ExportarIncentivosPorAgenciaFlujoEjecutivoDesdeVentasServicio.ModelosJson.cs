#pragma warning disable S3235, S3459, S1144 // Modelos solo para deserialización System.Text.Json (payload desde Ventas); Sonar no sigue asignaciones por reflexión.

namespace Reportes.Infraestructura.Servicios;

public sealed partial class ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio
{
    /// <summary>
    /// Modelo de deserialización JSON; System.Text.Json rellena las propiedades de solo inicialización.
    /// </summary>
    private sealed class FilaTablaIncentivosPorAgenciaLiteDto
    {
        public string? Mes { get; init; }
        public int NumeroEjecutivos { get; init; }
        public decimal MetaPeriodo { get; init; }
        public decimal VentasPeriodo { get; init; }
        public decimal PuntosCobradosPeriodo { get; init; }
        public decimal PuntosDigitalizadosPeriodo { get; init; }
        public string? Cumplimiento { get; init; }
        public bool EsFilaTotales { get; init; }
        public List<VentaIncentivosMesLiteDto>? Ventas { get; init; }
    }

    private sealed class VentaIncentivosMesLiteDto
    {
        public string? Tipo { get; init; }
        public IncentivoResumenAgenciaMesLiteDto? ResumenAgencia { get; init; }
    }

    private sealed class IncentivoResumenAgenciaMesLiteDto
    {
        public string? CodigoAgencia { get; init; }
        public string? NombreAgencia { get; init; }
        public List<IncentivoResumenEjecutivosPorMesLiteDto>? NumeroEjecutivosPorMes { get; init; }
        public decimal MetaPeriodo { get; init; }
        public decimal VentasPeriodo { get; init; }
        public decimal PuntosCobradosPeriodo { get; init; }
        public decimal PuntosNoDigitalizadosPeriodo { get; init; }
        public string? Cumplimiento { get; init; }
    }

    private sealed class IncentivoResumenEjecutivosPorMesLiteDto
    {
        public DateTime PrimerDiaMes { get; init; }
        public string? EtiquetaMes { get; init; }
        public int NumeroEjecutivos { get; init; }
    }
}

#pragma warning restore S3235, S3459, S1144
