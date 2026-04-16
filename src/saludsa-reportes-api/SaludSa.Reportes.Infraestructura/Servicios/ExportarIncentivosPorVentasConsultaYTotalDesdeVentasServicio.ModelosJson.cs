using System.Diagnostics.CodeAnalysis;

#pragma warning disable S3235, S3459, S1144 // Modelos solo para deserialización System.Text.Json (payload desde Ventas); Sonar no sigue asignaciones por reflexión.

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Modelos JSON mínimos para deserializar las respuestas de Ventas (incentivos por ventas) en exportación.
/// Propiedades con <c>set</c> público: <see cref="System.Text.Json.JsonSerializer"/> las asigna al materializar (evita falsos positivos de análisis estático con <c>init</c>).
/// </summary>
[SuppressMessage(
    "Major Code Smell",
    "S3459:Unassigned members should be removed",
    Justification = "DTO para System.Text.Json: las propiedades se asignan al deserializar; Sonar no sigue reflexión.")]
[SuppressMessage(
    "Major Code Smell",
    "S1144:Unused private types or members should be removed",
    Justification = "Clases anidadas privadas usadas solo en deserialización JSON dentro del servicio de exportación.")]
public sealed partial class ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio
{
    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class RaizConsultarIncentivosVentasJson
    {
        public string? Ciudad { get; set; }

        public string? Departamento { get; set; }

        public List<FilaConsultarIncentivosVentasJson>? Filas { get; set; }
    }

    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class FilaConsultarIncentivosVentasJson
    {
        public string? Periodo { get; set; }

        public int NumeroVendedores { get; set; }

        public decimal MetaDepartamentoEnElPeriodo { get; set; }

        public decimal VentasDepartamentoEnElPeriodo { get; set; }

        public string? Cumplimiento { get; set; }

        public bool EsFilaTotales { get; set; }
    }

    [SuppressMessage(
        "Major Code Smell",
        "S3459:Unassigned members should be removed",
        Justification = "Propiedades asignadas por System.Text.Json.JsonSerializer al deserializar; el analizador no sigue reflexión.")]
    private sealed class TotalIncentivosVentasJson
    {
        public string? Mes { get; set; }

        public int NumeroEjecutivos { get; set; }

        public decimal MetaPeriodo { get; set; }

        public decimal VentasPeriodo { get; set; }

        public string? Cumplimiento { get; set; }
    }
}

#pragma warning restore S3235, S3459, S1144
