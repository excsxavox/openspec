using SaludSa.Compartido.Logging.Abstractions;
using Xunit;

namespace SaludSa.Compartido.PruebasUnitarias.Logging.Abstractions;

/// <summary>
/// Pruebas unitarias para <see cref="ApiExternaEvento"/>.
/// </summary>
public class ApiExternaEventoPruebasUnitarias
{
    [Fact]
    public void Constructor_TipoEvento_EsAuditoriaApiExterna()
    {
        var evento = new ApiExternaEvento();
        Assert.Equal("auditoria.api.externa", evento.TipoEvento);
    }

    [Fact]
    public void Propiedades_AsignacionYLectura_ConservanValores()
    {
        var request = new DateTime(2025, 1, 15, 10, 0, 0);
        var response = new DateTime(2025, 1, 15, 10, 0, 2);

        var evento = new ApiExternaEvento
        {
            NombreApiExterna = "Affinity",
            UrlRequest = "https://api.ejemplo.com/endpoint",
            MetodoHttp = "GET",
            PayloadRequest = null,
            PayloadResponse = "{\"data\":1}",
            ResultadoHttp = 200,
            FechaHoraRequest = request,
            FechaHoraResponse = response,
            Exito = true,
            CorrelacionId = "corr-1",
            ServicioOrigen = "MiApi"
        };

        Assert.Equal("Affinity", evento.NombreApiExterna);
        Assert.Equal("https://api.ejemplo.com/endpoint", evento.UrlRequest);
        Assert.Equal("GET", evento.MetodoHttp);
        Assert.Equal("{\"data\":1}", evento.PayloadResponse);
        Assert.Equal(200, evento.ResultadoHttp);
        Assert.True(evento.Exito);
        Assert.Equal(2000, evento.TiempoRespuestaMs);
        Assert.Equal("corr-1", evento.CorrelacionId);
        Assert.Equal("MiApi", evento.ServicioOrigen);
    }

    [Fact]
    public void TiempoRespuestaMs_DiferenciaEntreFechas_CalculaCorrectamente()
    {
        var evento = new ApiExternaEvento
        {
            FechaHoraRequest = new DateTime(2025, 1, 1, 0, 0, 0),
            FechaHoraResponse = new DateTime(2025, 1, 1, 0, 0, 3) // 3 segundos
        };
        Assert.Equal(3000, evento.TiempoRespuestaMs);
    }
}
