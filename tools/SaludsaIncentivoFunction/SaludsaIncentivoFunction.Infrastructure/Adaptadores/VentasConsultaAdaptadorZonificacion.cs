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
    /// Carga filas de <c>ZonificacionVenta</c> no eliminadas (sin filtrar por <c>Activo</c>, para incluir histórico en el período),
    /// recortadas al período del informe (solape con <c>FechaInicioCambio</c> / <c>FechaFinCambio</c> como en <see cref="ZonificacionVentaPerfilHelper.IntervaloReporteSolapaFila"/>).
    /// Si <see cref="ParametrosCargaZonificacionActiva.CodigoPerfilInforme"/> indica un perfil de incentivos (GERENTE, COMISIONA o VENDEDOR),
    /// además se filtra en SQL por columnas cuyo <c>CodigoPerfil</c> menciona alguno de esos códigos.
    /// </summary>
    /// <param name="context">Contexto de consulta de ventas.</param>
    /// <param name="parametros">Compañía, fechas, perfil, lugares y usuarios del informe.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de entidades de lectura de zonificación.</returns>
    internal static async Task<List<ZonificacionVentaLectura>> CargarZonificacionActivaAsync(
        VentasConsultaDbContext context,
        ParametrosCargaZonificacionActiva parametros,
        CancellationToken cancellationToken)
    {
        var query = context.ZonificacionVenta.AsNoTracking()
            .Where(z => z.IdCompania == parametros.IdCompania && z.FechaEliminacion == null)
            .Where(z =>
                (z.FechaInicioCambio == null || z.FechaInicioCambio < parametros.FechaFinReporte)
                && (z.FechaFinCambio == null || z.FechaFinCambio > parametros.FechaInicioReporte));

        if (parametros.IdsLugaresInforme is { Count: > 0 })
        {
            var idsLugar = parametros.IdsLugaresInforme.Where(x => x != Guid.Empty).Distinct().ToList();
            if (idsLugar.Count > 0)
                query = query.Where(z => idsLugar.Contains(z.IdLugar));
        }

        if (parametros.IdsUsuariosInforme is { Count: > 0 })
        {
            var idsUsuario = parametros.IdsUsuariosInforme.Where(x => x != Guid.Empty).Distinct().ToList();
            if (idsUsuario.Count > 0)
                query = query.Where(z => idsUsuario.Contains(z.IdUsuario));
        }

        if (ZonificacionVentaPerfilHelper.DebeFiltrarPorCodigoPerfilEnConsultaZonificacion(parametros.CodigoPerfilInforme))
        {
            var codGerente = ZonificacionVentaPerfilHelper.CodigoPerfilGerente;
            var codComisiona = ZonificacionVentaPerfilHelper.CodigoPerfilComisiona;
            var codVendedor = ZonificacionVentaPerfilHelper.CodigoPerfilVendedor;
            query = query.Where(z =>
                z.CodigoPerfil != null
                && (z.CodigoPerfil.Contains(codGerente)
                    || z.CodigoPerfil.Contains(codComisiona)
                    || z.CodigoPerfil.Contains(codVendedor)));
        }

        return await query.ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Tras <see cref="CargarZonificacionActivaAsync"/>: si el informe pide COMISIONA y/o VENDEDOR y no es informe GERENTE,
    /// quita filas cuyo <c>CodigoPerfil</c> es exclusivamente GERENTE, para no incluir gerentes al resolver usuarios desde zonas.
    /// </summary>
    /// <param name="filtro">Filtro con <c>CodigoPerfil</c> del informe.</param>
    /// <param name="zonas">Filas cargadas de zonificación.</param>
    /// <returns>Misma lista si no aplica el recorte; en caso contrario copia sin filas solo-gerente.</returns>
    internal static List<ZonificacionVentaLectura> AjustarZonificacionTrasCargaSiInformeComisionaVendedor(
        FiltroVentasResumen filtro,
        List<ZonificacionVentaLectura> zonas)
    {
        if (EsPerfilGerenteInforme(filtro.CodigoPerfil))
            return zonas;

        var informeComisionaOVendedor =
            ZonificacionVentaPerfilHelper.CodigoContienePerfil(filtro.CodigoPerfil, ZonificacionVentaPerfilHelper.CodigoPerfilComisiona)
            || ZonificacionVentaPerfilHelper.CodigoContienePerfil(filtro.CodigoPerfil, ZonificacionVentaPerfilHelper.CodigoPerfilVendedor);

        if (!informeComisionaOVendedor)
            return zonas;

        return zonas.Where(static z => !ZonificacionVentaPerfilHelper.FilaZonificacionEsExclusivamenteGerente(z)).ToList();
    }

    /// <summary>
    /// Une <see cref="FiltroVentasResumen.IdsGerentes"/> y <see cref="FiltroVentasResumen.IdsVendedores"/> para filtrar
    /// <c>ZonificacionVenta</c> por <c>IdUsuario</c> cuando alguna lista trae elementos.
    /// </summary>
    /// <param name="filtro">Filtro del informe.</param>
    /// <returns>Lista para <see cref="ParametrosCargaZonificacionActiva.IdsUsuariosInforme"/>; <c>null</c> si ambas listas están vacías o ausentes.</returns>
    internal static IReadOnlyList<Guid>? ObtenerIdsUsuariosGerentesYVendedoresParaCargaZonificacion(FiltroVentasResumen filtro)
    {
        var tieneGerentes = filtro.IdsGerentes is { Count: > 0 };
        var tieneVendedores = filtro.IdsVendedores is { Count: > 0 };
        if (!tieneGerentes && !tieneVendedores)
            return null;

        var lista = new List<Guid>();
        if (tieneGerentes)
            lista.AddRange(filtro.IdsGerentes!);
        if (tieneVendedores)
            lista.AddRange(filtro.IdsVendedores!);

        return lista.Where(static x => x != Guid.Empty).Distinct().ToList();
    }

    /// <summary>
    /// Arma <see cref="ParametrosCargaZonificacionActiva"/> desde el filtro del informe.
    /// Si hay <see cref="FiltroVentasResumen.IdsLugares"/>, solo se filtra por lugares (no por lista de usuarios).
    /// Si no hay lugares, se usa la unión de <see cref="FiltroVentasResumen.IdsGerentes"/> y <see cref="FiltroVentasResumen.IdsVendedores"/> para filtrar por <c>IdUsuario</c> cuando vengan informados (mutuamente excluyente con lugares en el contrato API).
    /// </summary>
    /// <param name="filtro">Filtro de ventas resumen.</param>
    /// <returns>Parámetros listos para <see cref="CargarZonificacionActivaAsync"/>.</returns>
    internal static ParametrosCargaZonificacionActiva CrearParametrosCargaZonificacionDesdeFiltro(FiltroVentasResumen filtro)
    {
        var tieneLugares = filtro.IdsLugares is { Count: > 0 };
        IReadOnlyList<Guid>? idsLugaresParam = tieneLugares ? filtro.IdsLugares : null;
        IReadOnlyList<Guid>? idsUsuariosParam = tieneLugares ? null : ObtenerIdsUsuariosGerentesYVendedoresParaCargaZonificacion(filtro);
        return new ParametrosCargaZonificacionActiva(
            filtro.IdCompania,
            filtro.FechaInicio,
            filtro.FechaFin,
            filtro.CodigoPerfil,
            idsLugaresParam,
            idsUsuariosParam);
    }

    /// <summary>
    /// Resuelve el conjunto de vendedores a incluir en la consulta: expansión gerente–comisionados,
    /// lista explícita de vendedores, inferencia desde <c>ZonificacionVenta</c> por lugares y <c>CodigoPerfil</c>,
    /// o sin restricción por vendedor.
    /// </summary>
    /// <param name="filtro">Filtro con perfil, lugares, vendedores y opcionalmente gerentes.</param>
    /// <param name="zonas">Zonificación (ya recortada por período, lugares y perfil en SQL cuando aplica).</param>
    /// <returns>
    /// Conjunto de GUID de vendedores; <c>null solo</c> si no hay ninguna restricción (consultar todos los que cumplan el resto del filtro).
    /// Si el informe solo trae lugares y no hay usuarios en zonificación, devuelve conjunto vacío (no ventas).
    /// </returns>
    internal static HashSet<Guid>? ResolverIdsVendedoresConsulta(
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas)
    {
        if (EsPerfilGerenteInforme(filtro.CodigoPerfil) && filtro.IdsGerentes is { Count: > 0 })
        {
            var idsDesdeVendedores = filtro.IdsVendedores == null
                ? Enumerable.Empty<Guid>()
                : filtro.IdsVendedores.Where(x => x != Guid.Empty);

            var idsDesdeGerentesYComisionados = filtro.IdsGerentes
                .Where(g => g != Guid.Empty)
                .SelectMany(g =>
                    new[] { g }.Concat(ZonificacionVentaPerfilHelper.ObtenerComisionadosEnEquipoDeGerente(
                        zonas, filtro.IdCompania, g, filtro.FechaInicio, filtro.FechaFin)));

            var setGerente = idsDesdeVendedores.Concat(idsDesdeGerentesYComisionados).ToHashSet();
            return setGerente.Count > 0 ? setGerente : null;
        }

        if (filtro.IdsVendedores is { Count: > 0 })
            return filtro.IdsVendedores.Where(x => x != Guid.Empty).ToHashSet();

        if (filtro.IdsLugares is { Count: > 0 })
        {
            return ZonificacionVentaPerfilHelper.ObtenerIdsUsuarioPorLugaresYPerfilInforme(
                zonas,
                filtro.IdCompania,
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.IdsLugares,
                filtro.CodigoPerfil);
        }

        return null;
    }

    /// <summary>
    /// Detalle Internacional: <see cref="FiltroVentasResumen.IdsVendedores"/>, <see cref="FiltroVentasResumen.IdsGerentes"/>
    /// y los <c>IdUsuario</c> de <paramref name="zonas"/> en un único conjunto (sin <see cref="Guid.Empty"/>).
    /// </summary>
    /// <param name="filtro">Filtro de la consulta.</param>
    /// <param name="zonas">Filas de zonificación ya cargadas.</param>
    /// <returns>Conjunto; <c>null</c> si queda vacío.</returns>
    internal static HashSet<Guid>? ObtenerConjuntoIdsVendedoresGerentesYZonasInternacional(
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas)
    {
        var conjunto = (filtro.IdsVendedores ?? Array.Empty<Guid>())
            .Concat(filtro.IdsGerentes ?? Array.Empty<Guid>())
            .Concat(zonas.Select(static z => z.IdUsuario))
            .Where(static id => id != Guid.Empty)
            .ToHashSet();
        return conjunto.Count > 0 ? conjunto : null;
    }

    /// <summary>
    /// Resuelve los gerentes para agregación del detalle Internacional con perfil GERENTE:
    /// lista explícita del filtro o, si viene vacía, usuarios con rol GERENTE en <c>ZonificacionVenta</c> para los lugares del informe.
    /// </summary>
    /// <param name="filtro">Filtro de la consulta.</param>
    /// <param name="zonas">Zonificación ya cargada para la compañía y período.</param>
    /// <returns>Lista ordenada de identificadores de gerente; vacía si el perfil no es GERENTE o no hay forma de determinar gerentes.</returns>
    internal static List<Guid> ResolverIdsGerentesParaInformeInternacional(
        FiltroVentasResumen filtro,
        IReadOnlyList<ZonificacionVentaLectura> zonas)
    {
        if (!EsPerfilGerenteInforme(filtro.CodigoPerfil))
            return new List<Guid>();

        if (filtro.IdsGerentes is { Count: > 0 })
            return filtro.IdsGerentes.Where(g => g != Guid.Empty).Distinct().OrderBy(x => x).ToList();

        if (filtro.IdsLugares is not { Count: > 0 })
            return new List<Guid>();

        return ZonificacionVentaPerfilHelper.ObtenerIdsGerentesPorLugaresEnPeriodo(
                zonas,
                filtro.IdCompania,
                filtro.IdsLugares,
                filtro.FechaInicio,
                filtro.FechaFin)
            .OrderBy(x => x)
            .ToList();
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
        if (idsVendedoresSet == null || !EsPerfilGerenteInforme(filtro.CodigoPerfil))
            return idsVendedoresSet;

        var idsGerentesInforme = ResolverIdsGerentesParaInformeInternacional(filtro, zonas);
        if (idsGerentesInforme.Count == 0)
            return idsVendedoresSet;

        idsVendedoresSet.UnionWith(
            idsGerentesInforme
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
        ZonificacionVentaPerfilHelper.CodigoContienePerfil(codigoPerfil, ZonificacionVentaPerfilHelper.CodigoPerfilGerente);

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
        ZonificacionVentaPerfilHelper.VentaCuentaComoEquipoDeGerenteHunter(
            zonas, idCompania, idGerente, idVendedorVenta, idLugarVenta, fechaVenta)
        || ZonificacionVentaPerfilHelper.VentaCuentaComoPropioGerenteEnRolGerente(
            zonas, idCompania, idGerente, idVendedorVenta, idLugarVenta, fechaVenta);

    /// <summary>
    /// Construye el filtro gerente–asesores para Internacional: COMISIONA y VENDEDOR en el mismo <c>IdLugar</c> que el gerente en el período (denominador del promedio HU).
    /// </summary>
    /// <param name="zonas">Zonificación activa.</param>
    /// <param name="filtro">Filtro con compañía y fechas.</param>
    /// <param name="idGerente">Identificador del gerente.</param>
    /// <returns>DTO con gerente y lista de asesores (sin el gerente).</returns>
    internal static GerenteVendedoresFiltro ConstruirFiltroGerenteDesdeZonificacion(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        FiltroVentasResumen filtro,
        Guid idGerente)
    {
        var asesores = ZonificacionVentaPerfilHelper.ObtenerAsesoresAgenciaGerenteParaPromedioInternacional(
            zonas, filtro.IdCompania, idGerente, filtro.FechaInicio, filtro.FechaFin);
        return new GerenteVendedoresFiltro(idGerente, asesores);
    }
}
