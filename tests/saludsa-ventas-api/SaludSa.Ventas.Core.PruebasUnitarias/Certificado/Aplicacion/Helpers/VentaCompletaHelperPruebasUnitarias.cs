using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="VentaCompletaHelper"/>.
/// </summary>
public class VentaCompletaHelperPruebasUnitarias
{
    [Fact]
    public void ConstruirNombreCompleto_ConNombresYApellidos_DeberiaRetornarConcatenado()
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez García",
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 1",
            CorreoElectronico: "juan@test.com");
        var interviniente = new Interviniente(datos, "test");

        var resultado = VentaCompletaHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Juan Pérez García", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_SoloRazonSocial_DeberiaRetornarRazonSocial()
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "RUC",
            NumeroIdentificacion: "1234567890001",
            Nombres: null,
            Apellidos: null,
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 1",
            RazonSocial: "Empresa SA",
            CorreoElectronico: "empresa@test.com");
        var interviniente = new Interviniente(datos, "test");

        var resultado = VentaCompletaHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal("Empresa SA", resultado);
    }

    [Fact]
    public void ConstruirNombreCompleto_RazonSocialNula_DeberiaRetornarCadenaVacia()
    {
        var datos = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "RUC",
            NumeroIdentificacion: "1234567890001",
            Nombres: null,
            Apellidos: null,
            IdCatProvincia: "P",
            IdCatCiudad: "Q",
            Direccion: "Calle 1",
            RazonSocial: null,
            CorreoElectronico: "e@t.com");
        var interviniente = new Interviniente(datos, "test");

        var resultado = VentaCompletaHelper.ConstruirNombreCompleto(interviniente);

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ConvertirMetodoPagoClienteADto_DeberiaMapearPropiedadesCorrectamente()
    {
        var idVentas = Guid.NewGuid();
        var metodoPago = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = Guid.NewGuid(),
            IdCatTipoMetodoPago = "TARJETA",
            InformacionMetodoPago = "{\"numero\":\"****1234\"}",
            Observaciones = "Observación",
            Activo = true,
            FechaCreacion = new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc)
        };

        var resultado = VentaCompletaHelper.ConvertirMetodoPagoClienteADto(metodoPago, idVentas);

        Assert.NotNull(resultado);
        Assert.Equal(metodoPago.IdMetodosPago, resultado.IdMetodosPago);
        Assert.Equal(idVentas, resultado.IdVentas);
        Assert.Equal("TARJETA", resultado.IdCatTipoMetodoPago);
        Assert.Equal(metodoPago.InformacionMetodoPago, resultado.InformacionMetodoPago);
        Assert.Equal("Observación", resultado.Observaciones);
        Assert.True(resultado.Activo);
        Assert.Equal(metodoPago.FechaCreacion, resultado.FechaCreacion);
    }
}
