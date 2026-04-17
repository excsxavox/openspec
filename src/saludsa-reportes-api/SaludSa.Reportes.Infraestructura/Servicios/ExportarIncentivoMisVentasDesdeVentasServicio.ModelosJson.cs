using System.Text.Json.Serialization;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Modelos JSON para deserializar la respuesta de incentivo mis ventas enviada por Ventas (mismos nombres que el DTO de Ventas.Core).
/// </summary>
public sealed partial class ExportarIncentivoMisVentasDesdeVentasServicio
{
    private sealed class IncentivoMisVentasRaizJson
    {
        [JsonPropertyName("cabecera")]
        public IncentivoMisVentasCabeceraJson? Cabecera { get; set; }

        [JsonPropertyName("tramosComisionMetaMensual")]
        public List<IncentivoMisVentasTramoComisionJson>? TramosComisionMetaMensual { get; set; }

        [JsonPropertyName("referenciasPuntosPorProducto")]
        public List<IncentivoMisVentasProductoPuntosJson>? ReferenciasPuntosPorProducto { get; set; }

        [JsonPropertyName("columnasMes")]
        public List<IncentivoMisVentasColumnaMesJson>? ColumnasMes { get; set; }

        [JsonPropertyName("conceptosCalculo")]
        public List<IncentivoMisVentasConceptoCalculoJson>? ConceptosCalculo { get; set; }

        [JsonPropertyName("secciones")]
        public List<IncentivoMisVentasSeccionJson>? Secciones { get; set; }
    }

    private sealed class IncentivoMisVentasCabeceraJson
    {
        [JsonPropertyName("sponsorNombre")]
        public string SponsorNombre { get; set; } = string.Empty;

        [JsonPropertyName("ubicacionTexto")]
        public string UbicacionTexto { get; set; } = string.Empty;

        [JsonPropertyName("periodoTexto")]
        public string PeriodoTexto { get; set; } = string.Empty;

        [JsonPropertyName("fechaInicio")]
        public DateTime? FechaInicio { get; set; }

        [JsonPropertyName("fechaFin")]
        public DateTime? FechaFin { get; set; }
    }

    private sealed class IncentivoMisVentasTramoComisionJson
    {
        [JsonPropertyName("etiqueta")]
        public string Etiqueta { get; set; } = string.Empty;

        [JsonPropertyName("montoUsd")]
        public decimal MontoUsd { get; set; }

        [JsonPropertyName("orden")]
        public int Orden { get; set; }
    }

    private sealed class IncentivoMisVentasProductoPuntosJson
    {
        [JsonPropertyName("nombreProducto")]
        public string NombreProducto { get; set; } = string.Empty;

        [JsonPropertyName("puntos")]
        public decimal Puntos { get; set; }

        [JsonPropertyName("orden")]
        public int Orden { get; set; }
    }

    private sealed class IncentivoMisVentasColumnaMesJson
    {
        [JsonPropertyName("clave")]
        public string Clave { get; set; } = string.Empty;

        [JsonPropertyName("etiquetaMes")]
        public string EtiquetaMes { get; set; } = string.Empty;
    }

    private sealed class IncentivoMisVentasConceptoCalculoJson
    {
        [JsonPropertyName("conceptoCalculo")]
        public string ConceptoCalculo { get; set; } = string.Empty;

        [JsonPropertyName("formatoValores")]
        public string FormatoValores { get; set; } = "decimal";

        [JsonPropertyName("valoresPorMes")]
        public Dictionary<string, IncentivoMisVentasCeldaJson>? ValoresPorMes { get; set; }
    }

    private sealed class IncentivoMisVentasCeldaJson
    {
        [JsonPropertyName("numero")]
        public decimal? Numero { get; set; }

        [JsonPropertyName("texto")]
        public string? Texto { get; set; }
    }

    private sealed class IncentivoMisVentasSeccionJson
    {
        [JsonPropertyName("orden")]
        public int Orden { get; set; }

        [JsonPropertyName("lineas")]
        public List<IncentivoMisVentasLineaMetricaJson>? Lineas { get; set; }
    }

    private sealed class IncentivoMisVentasLineaMetricaJson
    {
        [JsonPropertyName("conceptoCalculo")]
        public string ConceptoCalculo { get; set; } = string.Empty;

        [JsonPropertyName("formatoValores")]
        public string FormatoValores { get; set; } = "decimal";

        [JsonPropertyName("celdasPorMes")]
        public List<IncentivoMisVentasCeldaJson>? CeldasPorMes { get; set; }
    }

    private sealed class IncentivoMisVentasConceptoFilaExportacion
    {
        public string ConceptoCalculo { get; init; } = string.Empty;
        public string FormatoValores { get; init; } = "decimal";
        public IReadOnlyList<IncentivoMisVentasCeldaJson?> CeldasOrdenadasPorMes { get; init; } = Array.Empty<IncentivoMisVentasCeldaJson?>();
    }
}
