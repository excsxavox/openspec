namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Modelos JSON mínimos para deserializar las respuestas de Ventas (incentivos por puntos) en exportación.
/// Propiedades con <c>init</c>: <see cref="System.Text.Json.JsonSerializer"/> las asigna en la materialización; no se mutan después.
/// </summary>
/// <remarks>
/// La consulta «por agencia» se deserializa como lista o como fragmento <c>filas</c> del JSON; no existe envoltorio raíz dedicado en código.
/// </remarks>
public sealed partial class ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio
{
    private sealed class FilaPorAgenciaPuntosJson
    {
        public string? CodigoAgencia { get; init; }

        public string? TextoAgencia { get; init; }

        public Dictionary<string, int>? NumeroVendedoresPorMes { get; init; }

        public decimal MetaAgenciaEnElPeriodo { get; init; }

        public bool MetaDelPeriodoEsEnPuntos { get; init; }

        public decimal NumeroVentasAgenciasDelPeriodo { get; init; }

        public decimal PuntosCobradosEnElPeriodo { get; init; }

        public decimal PuntosNoDigitalizadosEnElPeriodo { get; init; }

        public string? Cumplimiento { get; init; }

        public List<VentaEjecutivoPuntosJson>? VentasRealizadasPorEjecutivo { get; init; }
    }

    private sealed class VentaEjecutivoPuntosJson
    {
        public string? IdVendedor { get; init; }

        public string? IdentificacionVendedor { get; init; }

        public string? NombreVendedor { get; init; }

        public string? Perfil { get; init; }

        public string? NombreAgencia { get; init; }

        public decimal PuntosVendidos { get; init; }

        public decimal PuntosNoCobrados { get; init; }

        public decimal PuntosCobrados { get; init; }

        public decimal PuntosCobradosMesesAnteriores { get; init; }

        public decimal PuntosNoDigitalizados { get; init; }
    }

    private sealed class RaizTotalPuntosJson
    {
        public List<FilaTotalPorMesPuntosJson>? Filas { get; init; }
    }

    private sealed class FilaTotalPorMesPuntosJson
    {
        public string? Mes { get; init; }

        public int NumeroEjecutivos { get; init; }

        public decimal MetaPeriodoPuntos { get; init; }

        public bool MetaPeriodoEsEnPuntos { get; init; }

        public decimal NumeroVentasPeriodo { get; init; }

        public decimal PuntosCobradosPeriodo { get; init; }

        public decimal PuntosDigitalizadosPeriodo { get; init; }

        public string? Cumplimiento { get; init; }

        public bool EsFilaTotales { get; init; }
    }
}
