using Microsoft.Extensions.DependencyInjection;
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
        services.AddScoped<IObtenerUsuarioCasoDeUso, ObtenerUsuarioCasoDeUso>();
        services.AddScoped<IObtenerUsuarioPorIdAffinityCasoDeUso, ObtenerUsuarioPorIdAffinityCasoDeUso>();
        services.AddScoped<IObtenerPorCorreoCasoDeUso, ObtenerPorCorreoCasoDeUso>();
        services.AddScoped<IObtenerIdAffinityPorCompaniaCasoDeUso, ObtenerIdAffinityPorCompaniaCasoDeUso>();
        services.AddScoped<IActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso, ActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso>();
        services.AddScoped<IObtenerLogoUrlPorIdAffinityCasoDeUso>(sp => new ObtenerLogoUrlPorIdAffinityCasoDeUso(
            sp.GetRequiredService<ICompaniaNegocioRepositorio>()));
        services.AddScoped(sp => new DatosActualizarUsuarioCasoDeUso(
            sp.GetRequiredService<IUsuarioRepositorio>(),
            sp.GetRequiredService<IJerarquiaZonaRepositorio>(),
            sp.GetRequiredService<ILugarRepositorio>(),
            sp.GetRequiredService<IUsuarioZonaRepositorio>(),
            sp.GetRequiredService<IUsuarioLugarRepositorio>(),
            sp.GetRequiredService<IServicioPerfilUsuario>(),
            sp.GetRequiredService<ILoggerPort>(),
            sp.GetRequiredService<JerarquiaHelper>()));
        services.AddScoped<ActualizarUsuarioCasoDeUso>(sp =>
            new ActualizarUsuarioCasoDeUso(sp.GetRequiredService<DatosActualizarUsuarioCasoDeUso>()));
        services.AddScoped<ICambiarEstadoUsuarioCasoDeUso, CambiarEstadoUsuarioCasoDeUso>();
        services.AddScoped<ListarUsuariosCasoDeUso>();
        services.AddScoped<ExportarUsuariosCasoDeUso>();
        services.AddScoped<ObtenerCompaniasJerarquicasCasoDeUso>();
        services.AddScoped<IObtenerJerarquiaCompaniasCasoDeUso, ObtenerJerarquiaCompaniasCasoDeUso>();
        services.AddScoped<IObtenerNegociosPorRolCasoDeUso, ObtenerNegociosPorRolCasoDeUso>();
        services.AddScoped<IObtenerNegociosCasoDeUso, ObtenerNegociosCasoDeUso>();
        services.AddScoped<IObtenerJerarquiaZonasCasoDeUso, ObtenerJerarquiaZonasCasoDeUso>();
        services.AddScoped<IObtenerJerarquiaLugaresCasoDeUso, ObtenerJerarquiaLugaresCasoDeUso>();
        services.AddScoped<IObtenerLugarPorIdCasoDeUso, ObtenerLugarPorIdCasoDeUso>();
        services.AddScoped<IObtenerLugarPorIdAffinityCasoDeUso, ObtenerLugarPorIdAffinityCasoDeUso>();
        services.AddScoped<IObtenerZonaPorIdCasoDeUso, ObtenerZonaPorIdCasoDeUso>();
        services.AddScoped<IObtenerZonaPorIdAffinityCasoDeUso, ObtenerZonaPorIdAffinityCasoDeUso>();
        services.AddScoped<IObtenerContextoZonaUsuarioCasoDeUso, ObtenerContextoZonaUsuarioCasoDeUso>();
        services.AddScoped<IObtenerIdsLugaresIncluyendoHijosCasoDeUso, ObtenerIdsLugaresIncluyendoHijosCasoDeUso>();
        services.AddScoped<IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso, FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso>();
        services.AddScoped<IObtenerPlantillaUsuarioCasoDeUso, ObtenerPlantillaUsuarioCasoDeUso>();
        services.AddScoped<IObtenerUsuariosPorJerarquiaCasoDeUso, ObtenerUsuariosPorJerarquiaCasoDeUso>();
        services.AddScoped<IObtenerUsuariosPorLugaresCasoDeUso>(sp => new ObtenerUsuariosPorLugaresCasoDeUso(
            sp.GetRequiredService<IUsuarioRepositorio>(),
            sp.GetRequiredService<IServicioPerfilUsuario>(),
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
