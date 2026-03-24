using Microsoft.EntityFrameworkCore;
using SaludSa.IncentivoFunction.Domain.Entidades;
using SaludSa.IncentivoFunction.Infrastructure;
using SaludSa.IncentivoFunction.Infrastructure.DbContext;
using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Resolución de filtros por <c>ZonificacionVenta</c> y equipos de gerente para las consultas del adaptador de ventas.
/// </summary>
internal static class VentasConsultaAdaptadorZonificacion
{
    /// <summary>
    /// Carga las filas de zonificación de venta activas y no eliminadas para la compañía indicada.
    /// </summary>
    /// <param name="context">Contexto de consulta de ventas.</param>
    /// <param name="idCompania">Identificador de la compañía.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de entidades de lectura de zonificación.</returns>
    internal static async Task<List<ZonificacionVentaLectura>> CargarZonificacionActivaAsync(
        VentasConsultaDbContext context,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        return await context.ZonificacionVenta.AsNoTracking()
            .Where(z => z.IdCompania == idCompania && z.Activo && z.FechaEliminacion == null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Resuelve el conjunto de vendedores a incluir en la consulta: filtro explícito, o expansión con gerentes y comisionados si el perfil es gerente.
    /// </summary>
    /// <param name="filtro">Filtro con perfil, ids de vendedores y opcionalmente gerentes.</param>
    /// <param name="zonas">Zonificación para obtener comisionados del equipo de cada gerente.</param>
    /// <returns>Conjunto de GUID de vendedores; <c>null</c> si no hay restricción (consultar todos los que cumplan el resto del filtro).</returns>
    internal static HashSet<Guid>? ResolverIdsVendedoresConsulta(
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas)
    {
        if (!EsPerfilGerenteInforme(filtro.CodigoPerfil))
        {
            return filtro.IdsVendedores is { Count: > 0 }
                ? filtro.IdsVendedores.Where(x => x != Guid.Empty).ToHashSet()
                : null;
        }

        if (filtro.IdsGerentes is not { Count: > 0 })
        {
            return filtro.IdsVendedores is { Count: > 0 }
                ? filtro.IdsVendedores.Where(x => x != Guid.Empty).ToHashSet()
                : null;
        }

        var idsDesdeVendedores = filtro.IdsVendedores == null
            ? Enumerable.Empty<Guid>()
            : filtro.IdsVendedores.Where(x => x != Guid.Empty);

        var idsDesdeGerentesYComisionados = filtro.IdsGerentes
            .Where(g => g != Guid.Empty)
            .SelectMany(g =>
                new[] { g }.Concat(ZonificacionVentaPerfilHelper.ObtenerComisionadosEnEquipoDeGerente(
                    zonas, filtro.IdCompania, g, filtro.FechaInicio, filtro.FechaFin)));

        var set = idsDesdeVendedores.Concat(idsDesdeGerentesYComisionados).ToHashSet();

        return set.Count > 0 ? set : null;
    }

    /// <summary>
    /// Hunter: si el informe es por gerente, amplía el conjunto de vendedores con usuarios COMISIONA o VENDEDOR en el equipo según <c>ZonificacionVenta</c>.
    /// </summary>
    /// <param name="idsVendedoresSet">Conjunto base devuelto por <see cref="ResolverIdsVendedoresConsulta"/>; no modifica si es <c>null</c>.</param>
    /// <param name="filtro">Debe incluir gerentes y perfil gerente para que aplique la unión.</param>
    /// <param name="zonas">Zonificación activa para resolver el equipo Hunter.</param>
    /// <returns>El mismo conjunto ampliado in-place o sin cambios si no aplica.</returns>
    internal static HashSet<Guid>? AmpliarIdsParaConsultaHunter(
        HashSet<Guid>? idsVendedoresSet,
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas)
    {
        if (idsVendedoresSet == null || !EsPerfilGerenteInforme(filtro.CodigoPerfil) || filtro.IdsGerentes is not { Count: > 0 })
            return idsVendedoresSet;

        idsVendedoresSet.UnionWith(
            filtro.IdsGerentes
                .Where(g => g != Guid.Empty)
                .SelectMany(g => ZonificacionVentaPerfilHelper.ObtenerEquipoGerenteHunter(
                    zonas, filtro.IdCompania, g, filtro.FechaInicio, filtro.FechaFin)));

        return idsVendedoresSet;
    }

    /// <summary>
    /// Arma el filtro gerente–vendedores para Hunter usando el equipo Hunter (comisiona/vendedor) del gerente en el rango de fechas.
    /// </summary>
    /// <param name="zonas">Zonificación activa.</param>
    /// <param name="filtro">Filtro con compañía y fechas.</param>
    /// <param name="idGerente">Identificador del gerente.</param>
    /// <returns>DTO con gerente y lista de vendedores del equipo Hunter.</returns>
    internal static GerenteVendedoresFiltro ConstruirFiltroGerenteHunterDesdeZonificacion(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        FiltroVentasResumen filtro,
        Guid idGerente)
    {
        var equipo = ZonificacionVentaPerfilHelper.ObtenerEquipoGerenteHunter(
            zonas, filtro.IdCompania, idGerente, filtro.FechaInicio, filtro.FechaFin);
        return new GerenteVendedoresFiltro(idGerente, equipo);
    }

    /// <summary>
    /// Indica si el código de perfil corresponde al informe visto como gerente (mismo código que en <c>ZonificacionVentaPerfilHelper</c>).
    /// </summary>
    /// <param name="codigoPerfil">Código de perfil del filtro; puede ser nulo.</param>
    /// <returns><c>true</c> si es perfil gerente; en caso contrario <c>false</c>.</returns>
    internal static bool EsPerfilGerenteInforme(string? codigoPerfil) =>
        string.Equals(codigoPerfil, ZonificacionVentaPerfilHelper.CodigoPerfilGerente, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Determina si una venta debe contarse para el gerente en Internacional (equipo del gerente o venta propia del gerente en rol gerente).
    /// </summary>
    /// <param name="zonas">Zonificación activa.</param>
    /// <param name="idCompania">Compañía de la venta.</param>
    /// <param name="idGerente">Gerente del informe.</param>
    /// <param name="idVendedorVenta">Vendedor registrado en la venta.</param>
    /// <param name="idLugarVenta">Lugar de la venta.</param>
    /// <param name="fechaVenta">Fecha de la venta.</param>
    /// <returns><c>true</c> si la venta entra en el agregado del gerente.</returns>
    internal static bool IncluyeVentaParaGerenteInternacional(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idGerente,
        Guid idVendedorVenta,
        Guid idLugarVenta,
        DateTime fechaVenta) =>
        ZonificacionVentaPerfilHelper.VentaCuentaComoEquipoDeGerente(
            zonas, idCompania, idGerente, idVendedorVenta, idLugarVenta, fechaVenta)
        || ZonificacionVentaPerfilHelper.VentaCuentaComoPropioGerenteEnRolGerente(
            zonas, idCompania, idGerente, idVendedorVenta, idLugarVenta, fechaVenta);

    /// <summary>
    /// Construye el filtro gerente–comisionados para Internacional (equipo estándar de comisionados, no el conjunto Hunter).
    /// </summary>
    /// <param name="zonas">Zonificación activa.</param>
    /// <param name="filtro">Filtro con compañía y fechas.</param>
    /// <param name="idGerente">Identificador del gerente.</param>
    /// <returns>DTO con gerente y lista de comisionados del equipo.</returns>
    internal static GerenteVendedoresFiltro ConstruirFiltroGerenteDesdeZonificacion(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        FiltroVentasResumen filtro,
        Guid idGerente)
    {
        var comisionados = ZonificacionVentaPerfilHelper.ObtenerComisionadosEnEquipoDeGerente(
            zonas, filtro.IdCompania, idGerente, filtro.FechaInicio, filtro.FechaFin);
        return new GerenteVendedoresFiltro(idGerente, comisionados);
    }
}
