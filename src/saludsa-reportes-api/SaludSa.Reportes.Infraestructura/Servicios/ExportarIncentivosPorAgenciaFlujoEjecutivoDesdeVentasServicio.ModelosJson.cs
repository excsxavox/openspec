using System.Diagnostics.CodeAnalysis;

#pragma warning disable S3235, S3459, S1144 // Modelos solo para deserialización System.Text.Json (payload desde Ventas); Sonar no sigue asignaciones por reflexión.

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Modelos JSON mínimos para deserializar respuestas de Ventas en exportación por agencia / flujo ejecutivo.
/// Propiedades con <c>set</c> público: <see cref="System.Text.Json.JsonSerializer"/> las asigna al materializar (evita falsos positivos con <c>init</c>).
/// </summary>
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "DTO para System.Text.Json: las propiedades se asignan al deserializar; Sonar no sigue reflexión.")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Clases anidadas privadas usadas solo en deserialización JSON dentro del servicio de exportación.")]
public sealed partial class ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio
{
    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class FilaTablaIncentivosPorAgenciaLiteDto
    {
        public string? Mes { get; set; }

        public int NumeroEjecutivos { get; set; }

        public decimal MetaPeriodo { get; set; }

        public decimal VentasPeriodo { get; set; }

        public decimal PuntosCobradosPeriodo { get; set; }

        public decimal PuntosDigitalizadosPeriodo { get; set; }

        public string? Cumplimiento { get; set; }

        public bool EsFilaTotales { get; set; }

        public List<VentaIncentivosMesLiteDto>? Ventas { get; set; }
    }

    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class VentaIncentivosMesLiteDto
    {
        public string? Tipo { get; set; }

        public IncentivoResumenAgenciaMesLiteDto? ResumenAgencia { get; set; }
    }

    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class IncentivoResumenAgenciaMesLiteDto
    {
        public string? CodigoAgencia { get; set; }

        public string? NombreAgencia { get; set; }

        public List<IncentivoResumenEjecutivosPorMesLiteDto>? NumeroEjecutivosPorMes { get; set; }

        public decimal MetaPeriodo { get; set; }

        public decimal VentasPeriodo { get; set; }

        public decimal PuntosCobradosPeriodo { get; set; }

        public decimal PuntosNoDigitalizadosPeriodo { get; set; }

        public string? Cumplimiento { get; set; }
    }

    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class IncentivoResumenEjecutivosPorMesLiteDto
    {
        public DateTime PrimerDiaMes { get; set; }

        public string? EtiquetaMes { get; set; }

        public int NumeroEjecutivos { get; set; }
    }
}

#pragma warning restore S3235, S3459, S1144
