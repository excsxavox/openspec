using SaludSa.Compartido.Infraestructura.Clientes;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="CustomerSupportClienteOptions"/>.
/// </summary>
public class CustomerSupportClienteOptionsPruebasUnitarias
{
    [Fact]
    public void CustomerSupportClienteOptions_BaseUrl_DeberiaTenerValorPorDefectoVacio()
    {
        var opciones = new CustomerSupportClienteOptions();
        Assert.Equal(string.Empty, opciones.BaseUrl);
    }

    [Fact]
    public void CustomerSupportClienteOptions_BaseUrl_DeberiaPermitirAsignacion()
    {
        const string url = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007";
        var opciones = new CustomerSupportClienteOptions { BaseUrl = url };
        Assert.Equal(url, opciones.BaseUrl);
    }

    [Fact]
    public void CustomerSupportClienteOptions_BaseUrl_DeberiaPermitirSetter()
    {
        var opciones = new CustomerSupportClienteOptions();
        opciones.BaseUrl = "https://api.customersupport.test";
        Assert.Equal("https://api.customersupport.test", opciones.BaseUrl);
    }
}
