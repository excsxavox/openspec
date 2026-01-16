using Microsoft.Extensions.DependencyInjection;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso y Servicios de Dominio)
    /// </summary>
    public static IServiceCollection AgregarNucleoUsuarios(this IServiceCollection services)
    {
        // Servicios de dominio
        services.AddScoped<IServicioJerarquiaCompania, ServicioJerarquiaCompania>();
        services.AddScoped<IServicioJerarquiaZona, ServicioJerarquiaZona>();
        services.AddScoped<IServicioJerarquiaLugar, ServicioJerarquiaLugar>();

        // Casos de uso
        services.AddScoped<CrearUsuarioCasoDeUso>();
        services.AddScoped<ObtenerUsuarioCasoDeUso>();
        services.AddScoped<ObtenerPorCorreoCasoDeUso>();
        services.AddScoped<ActualizarUsuarioCasoDeUso>();
        services.AddScoped<CambiarEstadoUsuarioCasoDeUso>();
        services.AddScoped<ListarUsuariosCasoDeUso>();
        services.AddScoped<ExportarUsuariosCasoDeUso>();
        services.AddScoped<ObtenerCompaniasJerarquicasCasoDeUso>();
        services.AddScoped<ObtenerJerarquiaZonasCasoDeUso>();
        services.AddScoped<ObtenerJerarquiaLugaresCasoDeUso>();
        services.AddScoped<ObtenerPlantillaUsuarioCasoDeUso>();
        services.AddScoped<ObtenerUsuariosPorJerarquiaCasoDeUso>();
        services.AddScoped<IProveedorDatosPlantillaUsuario, ProveedorDatosPlantillaUsuario>();
        services.AddScoped<IGeneradorPlantillaUsuario, GeneradorPlantillaUsuario>();

        return services;
    }
}
