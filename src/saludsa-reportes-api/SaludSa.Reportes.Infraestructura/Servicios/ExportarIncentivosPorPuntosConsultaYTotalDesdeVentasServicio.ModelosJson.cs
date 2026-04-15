namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Modelos JSON mínimos para deserializar las respuestas de Ventas (incentivos por puntos) en exportación.
/// </summary>
public sealed partial class ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio
{
    private sealed class RaizConsultarPuntosJson
    {
        public List<FilaPorAgenciaPuntosJson>? Filas { get; set; }
    }

    private sealed class FilaPorAgenciaPuntosJson
    {
        public string? CodigoAgencia { get; set; }

        public string? TextoAgencia { get; set; }

        public Dictionary<string, int>? NumeroVendedoresPorMes { get; set; }

        public decimal MetaAgenciaEnElPeriodo { get; set; }

        public bool MetaDelPeriodoEsEnPuntos { get; set; }

        public decimal NumeroVentasAgenciasDelPeriodo { get; set; }

        public decimal PuntosCobradosEnElPeriodo { get; set; }

        public decimal PuntosNoDigitalizadosEnElPeriodo { get; set; }

        public string? Cumplimiento { get; set; }

        public List<VentaEjecutivoPuntosJson>? VentasRealizadasPorEjecutivo { get; set; }
    }

    private sealed class VentaEjecutivoPuntosJson
    {
        public string? IdVendedor { get; set; }

        public string? IdentificacionVendedor { get; set; }

        public string? NombreVendedor { get; set; }

        public string? Perfil { get; set; }

        public string? NombreAgencia { get; set; }

        public decimal PuntosVendidos { get; set; }

        public decimal PuntosNoCobrados { get; set; }

        public decimal PuntosCobrados { get; set; }

        public decimal PuntosCobradosMesesAnteriores { get; set; }

        public decimal PuntosNoDigitalizados { get; set; }
    }

    private sealed class RaizTotalPuntosJson
    {
        public List<FilaTotalPorMesPuntosJson>? Filas { get; set; }
    }

    private sealed class FilaTotalPorMesPuntosJson
    {
        public string? Mes { get; set; }

        public int NumeroEjecutivos { get; set; }

        public decimal MetaPeriodoPuntos { get; set; }

        public bool MetaPeriodoEsEnPuntos { get; set; }

        public decimal NumeroVentasPeriodo { get; set; }

        public decimal PuntosCobradosPeriodo { get; set; }

        public decimal PuntosDigitalizadosPeriodo { get; set; }

        public string? Cumplimiento { get; set; }

        public bool EsFilaTotales { get; set; }
    }
}
