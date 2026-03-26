using Reportes.Aplicacion.Helpers;
using Reportes.Aplicacion.Validaciones;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="FechaHelper"/>.
/// </summary>
public class FechaHelperPruebasUnitarias
{
    [Fact]
    public void ValidarFechaHastaObligatoria_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            FechaHelper.ValidarFechaHastaObligatoria(null!));

        Assert.Equal("request", ex.ParamName);
        Assert.Contains(MensajesValidacion.CampoFechaHastaObligatorioYNoVacio, ex.Message);
    }

    [Fact]
    public void ValidarFechaHastaObligatoria_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            FechaHelper.ValidarFechaHastaObligatoria(""));

        Assert.Equal("request", ex.ParamName);
    }

    [Fact]
    public void ValidarFechaHastaObligatoria_ConFechaHastaValida_NoDeberiaLanzar()
    {
        var ex = Record.Exception(() => FechaHelper.ValidarFechaHastaObligatoria("13/02/2024"));
        Assert.Null(ex);
    }

    [Fact]
    public void NormalizarPrimerDiaDelMes_ConCualquierDia_DeberiaRetornarDiaUnoMismoMesYAnio()
    {
        var entrada = new DateTime(2026, 2, 15, 14, 30, 0);

        var resultado = FechaHelper.NormalizarPrimerDiaDelMes(entrada);

        Assert.Equal(new DateTime(2026, 2, 1), resultado);
    }

    [Fact]
    public void NormalizarPrimerDiaDelMes_ConYaDiaUno_DeberiaRetornarIgual()
    {
        var entrada = new DateTime(2024, 7, 1);

        var resultado = FechaHelper.NormalizarPrimerDiaDelMes(entrada);

        Assert.Equal(entrada.Date, resultado);
    }

    [Theory]
    [InlineData(23, 59, 59)]
    public void CalcularFechaHastaExclusiva_ConHoraFinDia_DeberiaRetornarDiaSiguienteInicio(int hora, int minuto, int segundo)
    {
        var fechaHasta = new DateTime(2024, 2, 13, hora, minuto, segundo);

        var resultado = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);

        Assert.Equal(new DateTime(2024, 2, 14, 0, 0, 0), resultado);
    }

    [Fact]
    public void CalcularFechaHastaExclusiva_ConHoraIntermedia_DeberiaUsarSoloDiaCalendario()
    {
        var fechaHasta = new DateTime(2024, 2, 13, 12, 0, 0);

        var resultado = FechaHelper.CalcularFechaHastaExclusiva(fechaHasta);

        // La hora no cuenta: el "hasta" inclusive es el día 13; exclusivo = inicio del 14.
        Assert.Equal(new DateTime(2024, 2, 14, 0, 0, 0), resultado);
    }

    [Fact]
    public void ObtenerLimiteExclusivoFinDiaFechaHasta_ConHoraIntermediaEnMismoDia_DeberiaExcluirDespuesDelDiaCalendario()
    {
        var fechaHasta = new DateTime(2024, 7, 31, 14, 30, 0);

        var resultado = FechaHelper.ObtenerLimiteExclusivoFinDiaFechaHasta(fechaHasta);

        Assert.Equal(new DateTime(2024, 8, 1, 0, 0, 0), resultado);
    }

    [Fact]
    public void ObtenerLimiteExclusivoFinDiaFechaHasta_ConMedianoche_DeberiaCoincidirConFinDiaInclusive()
    {
        var fechaHasta = new DateTime(2024, 7, 31, 0, 0, 0);

        var resultado = FechaHelper.ObtenerLimiteExclusivoFinDiaFechaHasta(fechaHasta);

        Assert.Equal(new DateTime(2024, 8, 1, 0, 0, 0), resultado);
    }

    [Fact]
    public void ConvertirYValidarFechas_ConFormatoValido_DeberiaRetornarFechasConvertidas()
    {
        const string fechaDesde = "01/02/2024";
        const string fechaHasta = "13/02/2024";

        var (desde, hasta) = FechaHelper.ConvertirYValidarFechas(fechaDesde, fechaHasta);

        Assert.NotNull(desde);
        Assert.Equal(new DateTime(2024, 2, 1, 0, 0, 0), desde!.Value);
        Assert.Equal(new DateTime(2024, 2, 13, 0, 0, 0), hasta);
    }

    [Fact]
    public void ConvertirYValidarFechas_ConFechaDesdeNull_DeberiaRetornarSoloFechaHasta()
    {
        const string fechaHasta = "13/02/2024";

        var (desde, hasta) = FechaHelper.ConvertirYValidarFechas(null, fechaHasta);

        Assert.Null(desde);
        Assert.Equal(new DateTime(2024, 2, 13, 0, 0, 0), hasta);
    }

    [Fact]
    public void ConvertirYValidarFechas_ConFechaDesdeMayorQueHasta_DeberiaLanzarArgumentException()
    {
        const string fechaDesde = "20/02/2024";
        const string fechaHasta = "13/02/2024";

        var ex = Assert.Throws<ArgumentException>(() =>
            FechaHelper.ConvertirYValidarFechas(fechaDesde, fechaHasta));

        Assert.Contains("no puede ser mayor", ex.Message);
    }

    [Fact]
    public void ConvertirYValidarFechas_ConFormatoFechaHastaInvalido_DeberiaLanzarArgumentException()
    {
        const string fechaHasta = "fecha-invalida";

        var ex = Assert.Throws<ArgumentException>(() =>
            FechaHelper.ConvertirYValidarFechas(null, fechaHasta));

        Assert.Contains("incorrecto", ex.Message);
    }

    [Fact]
    public void CalcularFechaHastaExclusivaDetallePagos_RangoMesPrimerDiaHasta_DeberiaTratarHastaComoExclusivo()
    {
        var desde = new DateTime(2025, 3, 1, 0, 0, 0);
        var hasta = new DateTime(2025, 4, 1, 0, 0, 0);

        var resultado = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(desde, hasta);

        // Igual que SQL: CMP_FECHA_PAGADA < '2025-04-01' (marzo completo; no incluir 1-abr).
        Assert.Equal(new DateTime(2025, 4, 1, 0, 0, 0), resultado);
    }

    [Fact]
    public void CalcularFechaHastaExclusivaDetallePagos_HastaUltimoDiaMes_DeberiaSumarUnDia()
    {
        var desde = new DateTime(2025, 3, 1, 0, 0, 0);
        var hasta = new DateTime(2025, 3, 31, 0, 0, 0);

        var resultado = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(desde, hasta);

        Assert.Equal(new DateTime(2025, 4, 1, 0, 0, 0), resultado);
    }

    [Fact]
    public void CalcularFechaHastaExclusivaDetallePagos_RangoLargoNoPrimerDia_DeberiaSumarUnDia()
    {
        var desde = new DateTime(2024, 3, 19, 0, 0, 0);
        var hasta = new DateTime(2026, 3, 19, 0, 0, 0);

        var resultado = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(desde, hasta);

        Assert.Equal(new DateTime(2026, 3, 20, 0, 0, 0), resultado);
    }

    [Fact]
    public void CalcularFechaHastaExclusivaDetallePagos_SinFechaDesde_DeberiaComportarseComoExclusivaEstandar()
    {
        var hasta = new DateTime(2025, 4, 1, 0, 0, 0);

        var resultado = FechaHelper.CalcularFechaHastaExclusivaDetallePagos(null, hasta);

        Assert.Equal(new DateTime(2025, 4, 2, 0, 0, 0), resultado);
    }
}
