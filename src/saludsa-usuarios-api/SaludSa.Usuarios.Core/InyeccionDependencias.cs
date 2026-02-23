using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Usuarios.Nucleo;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso y Servicios de Aplicación)
    /// </summary>
    public static IServiceCollection AgregarNucleoUsuarios(this IServiceCollection services)
    {
        // Servicios de aplicación
        services.AddScoped<IServicioJerarquiaCompania, ServicioJerarquiaCompania>();
        services.AddScoped<IServicioJerarquiaZona, ServicioJerarquiaZona>();
        services.AddScoped<IServicioJerarquiaLugar, ServicioJerarquiaLugar>();

        // Helpers compartidos
        services.AddScoped<JerarquiaHelper>();

        // Casos de uso
        services.AddScoped(sp => new DatosCrearUsuarioCasoDeUso(
            sp.GetRequiredService<IUsuarioRepositorio>(),
            sp.GetRequiredService<ICompaniaRepositorio>(),
            sp.GetRequiredService<ICompaniaNegocioRepositorio>(),
            sp.GetRequiredService<IJerarquiaZonaRepositorio>(),
            sp.GetRequiredService<ILugarRepositorio>(),
            sp.GetRequiredService<IUsuarioZonaRepositorio>(),
            sp.GetRequiredService<IUsuarioLugarRepositorio>(),
            sp.GetRequiredService<IServicioHash>(),
            sp.GetRequiredService<IServicioPerfilUsuario>(),
            sp.GetRequiredService<IServicioExternalEntraId>(),
            sp.GetRequiredService<IServicioInternalEntraId>(),
            sp.GetRequiredService<ILoggerPort>(),
            sp.GetRequiredService<JerarquiaHelper>()));
        services.AddScoped(sp => FabricaCrearUsuarioCasoDeUso.Crear(
            sp.GetRequiredService<DatosCrearUsuarioCasoDeUso>()));
        services.AddScoped<ObtenerUsuarioCasoDeUso>();
        services.AddScoped<ObtenerPorCorreoCasoDeUso>();
        services.AddScoped<ObtenerIdAffinityPorCompaniaCasoDeUso>();
        services.AddScoped(sp => new ObtenerLogoUrlPorIdAffinityCasoDeUso(
            sp.GetRequiredService<ICompaniaNegocioRepositorio>(),
            sp.GetRequiredService<ILogger<ObtenerLogoUrlPorIdAffinityCasoDeUso>>()));
        services.AddScoped(sp => new DatosActualizarUsuarioCasoDeUso(
            sp.GetRequiredService<IUsuarioRepositorio>(),
            sp.GetRequiredService<IJerarquiaZonaRepositorio>(),
            sp.GetRequiredService<ILugarRepositorio>(),
            sp.GetRequiredService<IUsuarioZonaRepositorio>(),
            sp.GetRequiredService<IUsuarioLugarRepositorio>(),
            sp.GetRequiredService<IServicioPerfilUsuario>(),
            sp.GetRequiredService<ILogger<ActualizarUsuarioCasoDeUso>>(),
            sp.GetRequiredService<JerarquiaHelper>()));
        services.AddScoped<ActualizarUsuarioCasoDeUso>(sp =>
            new ActualizarUsuarioCasoDeUso(sp.GetRequiredService<DatosActualizarUsuarioCasoDeUso>()));
        services.AddScoped<CambiarEstadoUsuarioCasoDeUso>();
        services.AddScoped<ListarUsuariosCasoDeUso>();
        services.AddScoped<ExportarUsuariosCasoDeUso>();
        services.AddScoped<ObtenerCompaniasJerarquicasCasoDeUso>();
        services.AddScoped<IObtenerJerarquiaCompaniasCasoDeUso, ObtenerJerarquiaCompaniasCasoDeUso>();
        services.AddScoped<IObtenerNegociosPorRolCasoDeUso, ObtenerNegociosPorRolCasoDeUso>();
        services.AddScoped<IObtenerNegociosCasoDeUso, ObtenerNegociosCasoDeUso>();
        services.AddScoped<ObtenerJerarquiaZonasCasoDeUso>();
        services.AddScoped<ObtenerJerarquiaLugaresCasoDeUso>();
        services.AddScoped<ObtenerLugarPorIdCasoDeUso>();
        services.AddScoped<ObtenerLugarPorIdAffinityCasoDeUso>();
        services.AddScoped<ObtenerZonaPorIdCasoDeUso>();
        services.AddScoped<ObtenerZonaPorIdAffinityCasoDeUso>();
        services.AddScoped<ObtenerContextoZonaUsuarioCasoDeUso>();
        services.AddScoped<ObtenerPlantillaUsuarioCasoDeUso>();
        services.AddScoped<ObtenerUsuariosPorJerarquiaCasoDeUso>();
        services.AddScoped<IObtenerUsuariosPorLugaresCasoDeUso>(sp => new ObtenerUsuariosPorLugaresCasoDeUso(
            sp.GetRequiredService<IUsuarioRepositorio>(),
            sp.GetRequiredService<ILoggerPort>()));
        services.AddScoped<IObtenerUsuariosPorPerfilYLugaresCasoDeUso>(sp => new ObtenerUsuariosPorPerfilYLugaresCasoDeUso(
            sp.GetRequiredService<IUsuarioRepositorio>(),
            sp.GetRequiredService<IServicioPerfilUsuario>(),
            sp.GetRequiredService<ILoggerPort>()));
        services.AddScoped<IProveedorDatosPlantillaUsuario, ProveedorDatosPlantillaUsuario>();
        services.AddScoped<IGeneradorPlantillaUsuario, GeneradorPlantillaUsuario>();

        return services;
    }
}
