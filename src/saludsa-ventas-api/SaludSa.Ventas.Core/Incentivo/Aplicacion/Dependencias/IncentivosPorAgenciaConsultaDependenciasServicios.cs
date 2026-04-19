using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Dependencias;

/// <summary>
/// Servicios externos y repositorio de presupuesto para
/// <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso.ConsultarIncentivosPorAgenciaCasoDeUso"/> (agrupación S107: máximo 7 parámetros por constructor).
/// </summary>
public sealed class IncentivosPorAgenciaConsultaDependenciasServicios
{
    /// <summary>
    /// Resolución de compañía alineada con la precarga y catálogos de lugares/zonas.
    /// </summary>
    public IServicioUsuarios ServicioUsuarios { get; }

    /// <summary>
    /// Catálogos Affinity (planes con <c>ProductoId</c> / <c>GrupoProductoId</c>).
    /// </summary>
    public IServicioCatalogos ServicioCatalogos { get; }

    /// <summary>
    /// Lectura de presupuesto de incentivos para número de ejecutivos.
    /// </summary>
    public IPresupuestoRepositorio PresupuestoRepositorio { get; }

    /// <summary>
    /// Zonificación vendedor–lugar y nombre de perfil (gRPC).
    /// </summary>
    public IIncentivosPorAgenciaZonificacionNombrePerfilPuerto ZonificacionNombrePerfilPuerto { get; }

    /// <summary>
    /// Resolución batch de nombres de perfil Nexsa (gRPC Perfil).
    /// </summary>
    public IObtenerNombresPerfilesPorIds ObtenerNombresPerfilesPorIds { get; }

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="IncentivosPorAgenciaConsultaDependenciasServicios"/>.
    /// </summary>
    /// <param name="servicioUsuarios">Servicio de usuarios y lugares.</param>
    /// <param name="servicioCatalogos">Servicio de catálogos Affinity.</param>
    /// <param name="presupuestoRepositorio">Repositorio de presupuesto.</param>
    /// <param name="zonificacionNombrePerfilPuerto">Puerto de zonificación y nombre de perfil.</param>
    /// <param name="obtenerNombresPerfilesPorIds">Cliente batch de nombres de perfil.</param>
    public IncentivosPorAgenciaConsultaDependenciasServicios(
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        IPresupuestoRepositorio presupuestoRepositorio,
        IIncentivosPorAgenciaZonificacionNombrePerfilPuerto zonificacionNombrePerfilPuerto,
        IObtenerNombresPerfilesPorIds obtenerNombresPerfilesPorIds)
    {
        ServicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        ServicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        PresupuestoRepositorio = presupuestoRepositorio
            ?? throw new ArgumentNullException(nameof(presupuestoRepositorio));
        ZonificacionNombrePerfilPuerto = zonificacionNombrePerfilPuerto
            ?? throw new ArgumentNullException(nameof(zonificacionNombrePerfilPuerto));
        ObtenerNombresPerfilesPorIds = obtenerNombresPerfilesPorIds
            ?? throw new ArgumentNullException(nameof(obtenerNombresPerfilesPorIds));
    }
}
