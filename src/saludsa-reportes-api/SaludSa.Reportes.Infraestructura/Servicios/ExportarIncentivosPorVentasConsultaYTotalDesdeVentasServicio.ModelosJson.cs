namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Modelos JSON mínimos para deserializar las respuestas de Ventas (incentivos por ventas) en exportación.
/// </summary>
public sealed partial class ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio
{
    private sealed class RaizConsultarIncentivosVentasJson
    {
        public string? Ciudad { get; set; }

        public string? Departamento { get; set; }

        public List<FilaConsultarIncentivosVentasJson>? Filas { get; set; }
    }

    private sealed class FilaConsultarIncentivosVentasJson
    {
        public string? Periodo { get; set; }

        public int NumeroVendedores { get; set; }

        public decimal MetaDepartamentoEnElPeriodo { get; set; }

        public decimal VentasDepartamentoEnElPeriodo { get; set; }

        public string? Cumplimiento { get; set; }

        public bool EsFilaTotales { get; set; }
    }

    private sealed class TotalIncentivosVentasJson
    {
        public string? Mes { get; set; }

        public int NumeroEjecutivos { get; set; }

        public decimal MetaPeriodo { get; set; }

        public decimal VentasPeriodo { get; set; }

        public string? Cumplimiento { get; set; }
    }
}
