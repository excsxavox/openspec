using Microsoft.Extensions.DependencyInjection;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependencias"/> del Core de Ventas.
/// </summary>
public class InyeccionDependenciasCorePruebasUnitarias
{
    [Fact]
    public void AgregarNucleoVentas_DeberiaRegistrarIConsultarDatosClienteProveedorCasoDeUso()
    {
        var services = new ServiceCollection();

        services.AgregarNucleoVentas();

        Assert.Contains(services, x => x.ServiceType == typeof(IConsultarDatosClienteProveedorCasoDeUso));
    }

    [Fact]
    public void AgregarNucleoVentas_DeberiaRegistrarIObtenerDetalleVentaFichaClienteCasoDeUso()
    {
        var services = new ServiceCollection();

        services.AgregarNucleoVentas();

        Assert.Contains(services, x => x.ServiceType == typeof(IObtenerDetalleVentaFichaClienteCasoDeUso));
    }

    [Fact]
    public void AgregarNucleoVentas_DeberiaRegistrarIConsultarSponsorsPorClienteCasoDeUso()
    {
        var services = new ServiceCollection();

        services.AgregarNucleoVentas();

        Assert.Contains(services, x => x.ServiceType == typeof(IConsultarSponsorsPorClienteCasoDeUso));
    }
}
