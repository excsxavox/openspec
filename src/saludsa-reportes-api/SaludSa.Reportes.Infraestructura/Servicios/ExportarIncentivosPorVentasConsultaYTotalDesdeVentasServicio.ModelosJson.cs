namespace Reportes.Infraestructura.Servicios;

#pragma warning disable S1144 // Modelos solo para deserialización System.Text.Json (payload desde Ventas); Sonar no sigue asignaciones por reflexión.

/// <summary>
/// Modelos JSON mínimos para deserializar las respuestas de Ventas (incentivos por ventas) en exportación.
/// Propiedades con <c>init</c>: <see cref="System.Text.Json.JsonSerializer"/> las asigna en la materialización; no se mutan después.
/// </summary>
public sealed partial class ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio
{
    private sealed class RaizConsultarIncentivosVentasJson
    {
        public string? Ciudad { get; init; }

        public string? Departamento { get; init; }

        public List<FilaConsultarIncentivosVentasJson>? Filas { get; init; }
    }

    private sealed class FilaConsultarIncentivosVentasJson
    {
        public string? Periodo { get; init; }

        public int NumeroVendedores { get; init; }

        public decimal MetaDepartamentoEnElPeriodo { get; init; }

        public decimal VentasDepartamentoEnElPeriodo { get; init; }

        public string? Cumplimiento { get; init; }

        public bool EsFilaTotales { get; init; }
    }

    private sealed class TotalIncentivosVentasJson
    {
        public string? Mes { get; init; }

        public int NumeroEjecutivos { get; init; }

        public decimal MetaPeriodo { get; init; }

        public decimal VentasPeriodo { get; init; }

        public string? Cumplimiento { get; init; }
    }

#pragma warning restore S1144
}
