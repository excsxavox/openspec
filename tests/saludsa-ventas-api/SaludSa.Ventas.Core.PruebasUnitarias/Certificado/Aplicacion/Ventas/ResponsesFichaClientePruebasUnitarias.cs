using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas;

/// <summary>
/// Pruebas que cubren la construcción y propiedades de los DTOs/Responses de ficha cliente.
/// </summary>
public class ResponsesFichaClientePruebasUnitarias
{
    [Fact]
    public void ConsultarInfoClienteResponse_ConTodasLasPropiedadesInicializadas_DeberiaExponerValores()
    {
        var response = new ConsultarInfoClienteResponse
        {
            DatosGenerales = new DatosGeneralesDto { Nombres = "Juan", Apellidos = "Pérez", Identificacion = "123" },
            InformacionProducto = new InformacionProductoDto { Venta = new InformacionVentaDto { Poliza = "POL-001" } },
            InformacionContratante = new InformacionIntervinienteBaseDto { NombresApellidos = "Juan Pérez" },
            InformacionTitular = new InformacionIntervinienteBaseDto { Identificacion = "456" },
            DatosFacturacion = new DatosFacturacionDto { Email = "test@test.com" },
            Sponsors = new List<SponsorConPlanesDto> { new() { Nombre = "Sponsor A" } }
        };

        Assert.NotNull(response.DatosGenerales);
        Assert.Equal("Juan", response.DatosGenerales.Nombres);
        Assert.NotNull(response.InformacionProducto);
        Assert.Equal("POL-001", response.InformacionProducto.Venta.Poliza);
        Assert.NotNull(response.Sponsors);
        Assert.Single(response.Sponsors);
        Assert.Equal("Sponsor A", response.Sponsors[0].Nombre);
    }

    [Fact]
    public void ConsultarProductosClienteResponse_ConProductosYTotal_DeberiaExponerValores()
    {
        var response = new ConsultarProductosClienteResponse
        {
            Productos = new List<ProductoClienteDto>
            {
                new() { Id = "v1", Nombre = "Plan A", Tarifa = "120.00", IdSponsor = "s1", NombreSponsor = "Sponsor X" }
            },
            TotalRegistros = 1
        };

        Assert.NotNull(response.Productos);
        Assert.Single(response.Productos);
        Assert.Equal("v1", response.Productos[0].Id);
        Assert.Equal("Plan A", response.Productos[0].Nombre);
        Assert.Equal(1, response.TotalRegistros);
    }

    [Fact]
    public void DetalleVentaFichaClienteResponse_ConTodasLasSecciones_DeberiaExponerValores()
    {
        var response = new DetalleVentaFichaClienteResponse
        {
            Producto = new InformacionProductoDto { Venta = new InformacionVentaDto { Certificado = "CERT-1" } },
            Contratante = new InformacionIntervinienteBaseDto { Identificacion = "123" },
            Facturacion = new DatosFacturacionDto { Telefono = "0999999999" },
            CoberturasBeneficios = new CoberturasBeneficiosDto { Coverages = "cov.html", AssistanceServices = "ast.html" },
            ProductoEspecificaciones = new ProductoEspecificacionesDto { Producto = "Prod", Plan = "Plan", ValorAnual = "100" },
            BienAsegurado = new BienAseguradoDto { Ciudad = "Guayaquil", Direccion = "Av 1", Material = "Madera" }
        };

        Assert.NotNull(response.Producto);
        Assert.Equal("CERT-1", response.Producto.Venta.Certificado);
        Assert.NotNull(response.CoberturasBeneficios);
        Assert.Equal("cov.html", response.CoberturasBeneficios.Coverages);
        Assert.Equal("ast.html", response.CoberturasBeneficios.AssistanceServices);
        Assert.NotNull(response.ProductoEspecificaciones);
        Assert.Equal("Prod", response.ProductoEspecificaciones.Producto);
        Assert.NotNull(response.BienAsegurado);
        Assert.Equal("Guayaquil", response.BienAsegurado.Ciudad);
        Assert.Equal("Madera", response.BienAsegurado.Material);
    }
}
