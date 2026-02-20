using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core;
using SaludSa.Perfil.Core.Aplicacion.Puertos;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para la configuración de inyección de dependencias del Core.
/// </summary>
public class InyeccionDependenciasCorePruebasUnitarias
{
    [Fact]
    public void AgregarNucleoPerfil_DeberiaRegistrarPuertosDeCasosDeUso()
    {
        var services = new ServiceCollection();
        services.AddScoped<IRepositorioPerfil>(_ => Mock.Of<IRepositorioPerfil>());
        services.AddScoped<IRepositorioUsuarioPerfil>(_ => Mock.Of<IRepositorioUsuarioPerfil>());
        services.AddScoped<IServicioMenuExterno>(_ => Mock.Of<IServicioMenuExterno>());
        services.AddScoped<ILoggerPort>(_ => Mock.Of<ILoggerPort>());

        services.AgregarNucleoPerfil();

        Assert.Contains(services, x => x.ServiceType == typeof(IListarPerfilesCasoDeUso));
        Assert.Contains(services, x => x.ServiceType == typeof(IBuscarPerfilesCasoDeUso));
        Assert.Contains(services, x => x.ServiceType == typeof(IObtenerPerfilPorIdCasoDeUso));
        Assert.Contains(services, x => x.ServiceType == typeof(IObtenerMenuUsuarioCasoDeUso));
        Assert.Contains(services, x => x.ServiceType == typeof(ICrearPerfilCasoDeUso));
        Assert.Contains(services, x => x.ServiceType == typeof(IActualizarPerfilCasoDeUso));
        Assert.Contains(services, x => x.ServiceType == typeof(ICambiarEstadoPerfilCasoDeUso));
    }
}
