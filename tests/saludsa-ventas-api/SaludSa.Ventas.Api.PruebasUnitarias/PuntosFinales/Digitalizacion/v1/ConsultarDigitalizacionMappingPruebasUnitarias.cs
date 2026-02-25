using System.Linq;
using SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Pruebas del mapeo desde <see cref="ConsultarDigitalizacionParametrosQuery"/> a <see cref="ConsultarDigitalizacionRequest"/>.
/// Refleja la lógica del GET del controlador para asegurar que identificacionTitular, documentos y estados se mapean correctamente.
/// </summary>
public class ConsultarDigitalizacionMappingPruebasUnitarias
{
    /// <summary>
    /// El GET del controlador construye el request desde parametros; verificamos que IdentificacionTitular, Documentos y Estados se incluyen.
    /// </summary>
    [Fact]
    public void MapeoDesdeParametrosQuery_ConIdentificacionTitularDocumentosYEstados_DeberiaReflejarlosEnElRequest()
    {
        var parametros = new ConsultarDigitalizacionParametrosQuery
        {
            IdTenant = null,
            IdentificacionTitular = "1234567890",
            Documentos = "DIGITALIZADOS",
            Estados = new[] { "Vigente", "Anulado" },
            Region = null,
            Pagina = 1,
            TamanoPagina = 25
        };

        var request = new ConsultarDigitalizacionRequest(
            Sponsor: parametros.IdTenant?.ToString(),
            IdentificacionTitular: parametros.IdentificacionTitular,
            Documentos: parametros.Documentos,
            Estados: parametros.Estados?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList(),
            GruposProducto: parametros.GruposProducto?.Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().ToList(),
            Productos: parametros.Productos?.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList(),
            Planes: parametros.Planes?.Where(pl => !string.IsNullOrWhiteSpace(pl)).Distinct().ToList(),
            Region: parametros.Region,
            FechaDesde: parametros.FechaDesde,
            FechaHasta: parametros.FechaHasta);

        Assert.Equal("1234567890", request.IdentificacionTitular);
        Assert.Equal("DIGITALIZADOS", request.Documentos);
        Assert.NotNull(request.Estados);
        Assert.Contains("Vigente", request.Estados);
        Assert.Contains("Anulado", request.Estados);
    }

    [Fact]
    public void MapeoDesdeParametrosQuery_ConEstadosVacios_DeberiaDejarEstadosNullOListaVacia()
    {
        var parametros = new ConsultarDigitalizacionParametrosQuery
        {
            Estados = Array.Empty<string>(),
            Pagina = 1,
            TamanoPagina = 10
        };

        var request = new ConsultarDigitalizacionRequest(
            Sponsor: parametros.IdTenant?.ToString(),
            IdentificacionTitular: parametros.IdentificacionTitular,
            Documentos: parametros.Documentos,
            Estados: parametros.Estados?.Where(e => !string.IsNullOrWhiteSpace(e)).ToList(),
            GruposProducto: parametros.GruposProducto?.Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().ToList(),
            Productos: parametros.Productos?.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList(),
            Planes: parametros.Planes?.Where(pl => !string.IsNullOrWhiteSpace(pl)).Distinct().ToList(),
            Region: parametros.Region,
            FechaDesde: parametros.FechaDesde,
            FechaHasta: parametros.FechaHasta);

        Assert.True(request.Estados == null || !request.Estados.Any());
    }
}
