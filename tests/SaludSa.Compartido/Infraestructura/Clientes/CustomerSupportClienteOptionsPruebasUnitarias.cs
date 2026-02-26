using SaludSa.Compartido.Infraestructura.Clientes;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="CustomerSupportClienteOptions"/>.
/// </summary>
public class CustomerSupportClienteOptionsPruebasUnitarias
{
    [Fact]
    public void BaseUrl_PorDefecto_DeberiaSerCadenaVacia()
    {
        var options = new CustomerSupportClienteOptions();
        Assert.Equal(string.Empty, options.BaseUrl);
    }

    [Fact]
    public void BaseUrl_Asignacion_DeberiaConservarValor()
    {
        var url = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007";
        var options = new CustomerSupportClienteOptions { BaseUrl = url };
        Assert.Equal(url, options.BaseUrl);
    }
}
