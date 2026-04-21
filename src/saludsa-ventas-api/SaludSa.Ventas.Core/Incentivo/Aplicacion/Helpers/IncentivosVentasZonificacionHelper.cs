using Zv = SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Reglas de <see cref="Zv.ZonificacionVenta"/> para agregados por ventas (gerente, COMISIONA, VENDEDOR, equipo).
/// </summary>
public static class IncentivosVentasZonificacionHelper
{
    /// <summary>Código de perfil gerente en zonificación.</summary>
    public const string CodigoPerfilGerente = "GERENTE";

    /// <summary>Código de perfil comisión en zonificación.</summary>
    public const string CodigoPerfilComisiona = "COMISIONA";

    /// <summary>Código de perfil vendedor en zonificación.</summary>
    public const string CodigoPerfilVendedor = "VENDEDOR";

    private static readonly char[] SeparadoresCodigoPerfil = { ',', ';', '|' };

    /// <summary>
    /// Indica si el código de perfil contiene el token indicado (coma, punto y coma o barra).
    /// </summary>
    public static bool CodigoContienePerfil(string? codigoPerfil, string perfilBuscado)
    {
        if (string.IsNullOrWhiteSpace(codigoPerfil) || string.IsNullOrWhiteSpace(perfilBuscado))
            return false;

        if (codigoPerfil.Split(SeparadoresCodigoPerfil, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(parte => parte.Equals(perfilBuscado, StringComparison.OrdinalIgnoreCase)))
            return true;

        return codigoPerfil.Trim().Equals(perfilBuscado, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Indica si el código de perfil de la fila de zonificación describe rol de incentivos (gerente, comisión o vendedor).
    /// </summary>
    public static bool CodigoPerfilIndicaRolIncentivoVentas(string? codigoPerfil) =>
        CodigoContienePerfil(codigoPerfil, CodigoPerfilGerente)
        || CodigoContienePerfil(codigoPerfil, CodigoPerfilComisiona)
        || CodigoContienePerfil(codigoPerfil, CodigoPerfilVendedor);

    /// <summary>
    /// Determina si la fila está vigente en la fecha (excluye eliminados lógicos; no usa el flag <c>Activo</c>).
    /// </summary>
    public static bool FilaVigenteEnFecha(Zv.ZonificacionVenta z, DateTime fechaUtc)
    {
        if (z.FechaEliminacion.HasValue)
            return false;

        var inicio = z.FechaInicioCambio ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Unspecified);
        if (fechaUtc < inicio)
            return false;

        if (!z.FechaFinCambio.HasValue)
            return true;

        return fechaUtc < z.FechaFinCambio.Value;
    }

    /// <summary>
    /// Indica si el usuario es gerente en el lugar y fecha.
    /// </summary>
    public static bool EsGerenteEnLugarYFecha(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idUsuario,
        Guid idLugar,
        DateTime fechaVenta)
    {
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario || z.IdLugar != idLugar)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (FilaVigenteEnFecha(z, fechaVenta))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Indica si el usuario tiene COMISIONA en el lugar y fecha.
    /// </summary>
    public static bool EsComisionaEnLugarYFecha(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idUsuario,
        Guid idLugar,
        DateTime fechaVenta)
    {
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario || z.IdLugar != idLugar)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona))
                continue;
            if (FilaVigenteEnFecha(z, fechaVenta))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Indica si el usuario tiene VENDEDOR en el lugar y fecha.
    /// </summary>
    public static bool EsVendedorEnLugarYFecha(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idUsuario,
        Guid idLugar,
        DateTime fechaVenta)
    {
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario || z.IdLugar != idLugar)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilVendedor))
                continue;
            if (FilaVigenteEnFecha(z, fechaVenta))
                return true;
        }

        return false;
    }

    /// <summary>
    /// La venta cuenta como equipo del gerente (COMISIONA o VENDEDOR mismo lugar y fecha).
    /// </summary>
    public static bool VentaCuentaComoEquipoDeGerenteIncentivosVentas(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        Guid idVendedorVenta,
        Guid idLugarVenta,
        DateTime fechaVenta)
    {
        if (idVendedorVenta == idGerente)
            return false;

        if (!EsGerenteEnLugarYFecha(zonas, idCompania, idGerente, idLugarVenta, fechaVenta))
            return false;

        return EsComisionaEnLugarYFecha(zonas, idCompania, idVendedorVenta, idLugarVenta, fechaVenta)
               || EsVendedorEnLugarYFecha(zonas, idCompania, idVendedorVenta, idLugarVenta, fechaVenta);
    }

    /// <summary>
    /// Venta propia del gerente en rol gerente.
    /// </summary>
    public static bool VentaCuentaComoPropioGerenteEnRolGerente(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        Guid idVendedorVenta,
        Guid idLugarVenta,
        DateTime fechaVenta)
    {
        if (idVendedorVenta != idGerente)
            return false;

        return EsGerenteEnLugarYFecha(zonas, idCompania, idGerente, idLugarVenta, fechaVenta);
    }

    /// <summary>
    /// Si el informe debe filtrar zonificación por códigos GERENTE, COMISIONA o VENDEDOR.
    /// </summary>
    public static bool DebeFiltrarPorCodigoPerfilEnConsultaZonificacion(string? codigoPerfilInforme)
    {
        if (string.IsNullOrWhiteSpace(codigoPerfilInforme))
            return false;

        return CodigoContienePerfil(codigoPerfilInforme, CodigoPerfilGerente)
               || CodigoContienePerfil(codigoPerfilInforme, CodigoPerfilComisiona)
               || CodigoContienePerfil(codigoPerfilInforme, CodigoPerfilVendedor);
    }

    /// <summary>
    /// Fila usable al inferir vendedores desde zonificación (solo lugares).
    /// </summary>
    public static bool FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(
        Zv.ZonificacionVenta z,
        string? codigoPerfilInforme)
    {
        if (!DebeFiltrarPorCodigoPerfilEnConsultaZonificacion(codigoPerfilInforme))
            return true;

        return z.CodigoPerfil != null
               && (CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente)
                   || CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona)
                   || CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilVendedor));
    }

    /// <summary>
    /// IdUsuario distintos vigentes en el período en los lugares dados.
    /// </summary>
    public static HashSet<Guid> ObtenerIdsUsuarioPorLugaresYPerfilInforme(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo,
        IReadOnlyList<Guid> idsLugares,
        string? codigoPerfilInforme)
    {
        var lugaresSet = idsLugares.Where(x => x != Guid.Empty).ToHashSet();
        if (lugaresSet.Count == 0)
            return new HashSet<Guid>();

        var resultado = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || !lugaresSet.Contains(z.IdLugar))
                continue;
            if (z.FechaEliminacion.HasValue)
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;
            if (!FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(z, codigoPerfilInforme))
                continue;
            if (z.IdUsuario != Guid.Empty)
                resultado.Add(z.IdUsuario);
        }

        return resultado;
    }

    /// <summary>
    /// IdUsuario con rol GERENTE en el período y lugares.
    /// </summary>
    public static HashSet<Guid> ObtenerIdsGerentesPorLugaresEnPeriodo(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        IReadOnlyList<Guid> idsLugares,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var lugaresSet = idsLugares.Where(x => x != Guid.Empty).ToHashSet();
        if (lugaresSet.Count == 0)
            return new HashSet<Guid>();

        var resultado = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || !lugaresSet.Contains(z.IdLugar))
                continue;
            if (z.FechaEliminacion.HasValue)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;
            if (z.IdUsuario != Guid.Empty)
                resultado.Add(z.IdUsuario);
        }

        return resultado;
    }

    /// <summary>
    /// Solape [inicio informe, fin informe) con vigencia de la fila.
    /// </summary>
    public static bool IntervaloReporteSolapaFila(
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo,
        Zv.ZonificacionVenta z)
    {
        var inicioZ = z.FechaInicioCambio ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Unspecified);
        var finZ = z.FechaFinCambio ?? DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Unspecified);
        return inicioZ < fechaFinReporteExclusivo && finZ > fechaInicioReporte;
    }

    /// <summary>
    /// COMISIONA en mismos lugares donde el gerente fue GERENTE.
    /// </summary>
    public static HashSet<Guid> ObtenerComisionadosEnEquipoDeGerente(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var lugaresGerente = ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
            zonas, idCompania, idGerente, fechaInicioReporte, fechaFinReporteExclusivo);
        if (lugaresGerente.Count == 0)
            return new HashSet<Guid>();

        return AcumularComisionadosEnLugaresDeGerenteEnPeriodo(
            zonas, idCompania, idGerente, lugaresGerente, fechaInicioReporte, fechaFinReporteExclusivo);
    }

    /// <summary>
    /// Lugares donde el usuario tiene rol GERENTE en <see cref="Zv.ZonificacionVenta"/> (campo <c>CodigoPerfil</c>
    /// contiene <see cref="CodigoPerfilGerente"/>), no eliminado, y solapando el período del informe (sin filtrar por <c>Activo</c>).
    /// </summary>
    public static HashSet<Guid> ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var lugaresGerente = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idGerente || z.FechaEliminacion.HasValue)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;
            lugaresGerente.Add(z.IdLugar);
        }

        return lugaresGerente;
    }

    /// <summary>
    /// Indica si el usuario es gerente de agencia en el período: existe zonificación con
    /// <c>CodigoPerfil</c> que contiene GERENTE y vigencia que solapa el informe (sin filtrar por <c>Activo</c>).
    /// </summary>
    public static bool UsuarioEsGerenteEnPeriodoSegunZonificacion(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idUsuario,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo) =>
        ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
                zonas,
                idCompania,
                idUsuario,
                fechaInicioReporte,
                fechaFinReporteExclusivo)
            .Count > 0;

    private static HashSet<Guid> AcumularComisionadosEnLugaresDeGerenteEnPeriodo(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        HashSet<Guid> lugaresGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var comisionados = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario == idGerente || z.FechaEliminacion.HasValue)
                continue;
            if (!lugaresGerente.Contains(z.IdLugar))
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;
            comisionados.Add(z.IdUsuario);
        }

        return comisionados;
    }

    /// <summary>
    /// Usuarios con rol <see cref="CodigoPerfilVendedor"/> en <c>ZonificacionVenta</c>: mismo <c>IdLugar</c> que uno de
    /// <paramref name="lugaresGerente"/>, solape de <paramref name="fechaInicioReporte"/>–<paramref name="fechaFinReporteExclusivo"/>
    /// y sin el propio gerente.
    /// </summary>
    private static HashSet<Guid> AcumularVendedoresPorCodigoEnLugaresGerenteEnPeriodo(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        HashSet<Guid> lugaresGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var equipo = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario == idGerente || z.FechaEliminacion.HasValue)
                continue;
            if (!lugaresGerente.Contains(z.IdLugar))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilVendedor))
                continue;
            equipo.Add(z.IdUsuario);
        }

        return equipo;
    }

    /// <summary>
    /// Vendedores del gerente: filas de <c>ZonificacionVenta</c> en los lugares donde el gerente tiene rol GERENTE,
    /// con vigencia que solapa el periodo y <c>CodigoPerfil</c> que incluye <see cref="CodigoPerfilVendedor"/>.
    /// </summary>
    public static HashSet<Guid> ObtenerEquipoGerenteIncentivosVentas(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var lugaresGerente = ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
            zonas, idCompania, idGerente, fechaInicioReporte, fechaFinReporteExclusivo);
        if (lugaresGerente.Count == 0)
            return new HashSet<Guid>();

        return AcumularVendedoresPorCodigoEnLugaresGerenteEnPeriodo(
            zonas, idCompania, idGerente, lugaresGerente, fechaInicioReporte, fechaFinReporteExclusivo);
    }

    /// <summary>
    /// Presupuesto vendedor: VENDEDOR → false; COMISIONA → true.
    /// </summary>
    public static bool? ResolverConPresupuestoVendedorIncentivosVentas(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idUsuario,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        var tieneVendedor = false;
        var tieneComisiona = false;
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario || z.FechaEliminacion.HasValue)
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
                continue;
            if (CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilVendedor))
                tieneVendedor = true;
            if (CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona))
                tieneComisiona = true;
        }

        if (tieneVendedor)
            return false;
        if (tieneComisiona)
            return true;
        return null;
    }

    /// <summary>
    /// IdPerfil Nexsa para el usuario en el período.
    /// </summary>
    public static Guid? ResolverIdPerfilDesdeZonificacionParaUsuario(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        Guid idCompania,
        Guid idUsuario,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporteExclusivo)
    {
        if (idUsuario == Guid.Empty)
            return null;

        return zonas
            .Where(static z => !z.FechaEliminacion.HasValue)
            .Where(z => z.IdCompania == idCompania && z.IdUsuario == idUsuario)
            .Where(z => z.IdPerfil.HasValue && z.IdPerfil.Value != Guid.Empty)
            .Where(z => IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporteExclusivo, z))
            .OrderBy(static z => z.IdZonificacionVenta)
            .Select(static z => z.IdPerfil)
            .FirstOrDefault();
    }
}
