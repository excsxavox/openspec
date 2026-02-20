using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Menu.Core.Aplicacion;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Core.PruebasUnitarias.Aplicacion;

/// <summary>
/// Pruebas unitarias para la configuración de inyección de dependencias de aplicación.
/// </summary>
public class InyeccionDependenciasAplicacionPruebasUnitarias
{
    [Fact]
    public void AgregarAplicacionMenu_DeberiaRegistrarServiciosEsperados()
    {
        var services = new ServiceCollection();

        services.AgregarAplicacionMenu();

        Assert.Contains(services, s => s.ServiceType == typeof(IObtenerComponentesServicio));
        Assert.Contains(services, s => s.ServiceType == typeof(IObtenerMenuCompletoServicio));
        Assert.Contains(services, s => s.ServiceType == typeof(IPermisoServicio));
        Assert.Contains(services, s => s.ServiceType == typeof(IComponenteUiPermisoServicio));
        Assert.Contains(services, s => s.ServiceType == typeof(IServicioValidacionPermisos));
    }
}
