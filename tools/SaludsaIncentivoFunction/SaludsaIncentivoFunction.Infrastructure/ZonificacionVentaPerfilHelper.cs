using SaludSa.IncentivoFunction.Infrastructure.Entidades;

namespace SaludSa.IncentivoFunction.Infrastructure;

/// <summary>
/// Utilidades para interpretar <see cref="ZonificacionVentaLectura"/> según reglas de incentivos (GERENTE, COMISIONA; VENDEDOR informativo en Internacional y Hunter).
/// Intervalo de vigencia por fila: [FechaInicioCambio, FechaFinCambio) con fin abierto si <see cref="ZonificacionVentaLectura.FechaFinCambio"/> es null.
/// </summary>
internal static class ZonificacionVentaPerfilHelper
{
    /// <summary>Código de perfil gerente en zonificación.</summary>
    internal const string CodigoPerfilGerente = "GERENTE";

    /// <summary>Código de perfil comisión en zonificación.</summary>
    internal const string CodigoPerfilComisiona = "COMISIONA";

    /// <summary>Código de perfil vendedor en zonificación (Hunter: sin presupuesto si aplica en el período).</summary>
    internal const string CodigoPerfilVendedor = "VENDEDOR";

    private static readonly char[] SeparadoresCodigoPerfil = { ',', ';', '|' };

    /// <summary>
    /// Indica si el código de perfil contiene el token indicado (separadores coma, punto y coma o barra).
    /// </summary>
    internal static bool CodigoContienePerfil(string? codigoPerfil, string perfilBuscado)
    {
        if (string.IsNullOrWhiteSpace(codigoPerfil) || string.IsNullOrWhiteSpace(perfilBuscado))
            return false;

        foreach (var parte in codigoPerfil.Split(SeparadoresCodigoPerfil, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (parte.Equals(perfilBuscado, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return codigoPerfil.Trim().Equals(perfilBuscado, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determina si la fila de zonificación está vigente en la fecha indicada (excluye eliminados e inactivos).
    /// </summary>
    internal static bool FilaVigenteEnFecha(ZonificacionVentaLectura z, DateTime fechaUtc)
    {
        if (!z.Activo || z.FechaEliminacion.HasValue)
            return false;

        var inicio = z.FechaInicioCambio ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Unspecified);
        if (fechaUtc < inicio)
            return false;

        if (!z.FechaFinCambio.HasValue)
            return true;

        return fechaUtc < z.FechaFinCambio.Value;
    }

    /// <summary>
    /// Indica si el usuario es gerente en el lugar y fecha dados.
    /// </summary>
    internal static bool EsGerenteEnLugarYFecha(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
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
    /// Indica si el usuario tiene perfil COMISIONA en el lugar y fecha (vendedor que comisiona bajo gerente).
    /// </summary>
    internal static bool EsComisionaEnLugarYFecha(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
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
    /// Indica si el usuario tiene perfil VENDEDOR en el lugar y fecha (Hunter: ventas de equipo del gerente aunque no comisionen).
    /// </summary>
    internal static bool EsVendedorEnLugarYFecha(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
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
    /// La venta cuenta como venta de equipo del gerente (vendedor comisiona en mismo lugar y fecha; el gerente es gerente en ese lugar y fecha).
    /// </summary>
    internal static bool VentaCuentaComoEquipoDeGerente(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idGerente,
        Guid idVendedorVenta,
        Guid idLugarVenta,
        DateTime fechaVenta)
    {
        if (idVendedorVenta == idGerente)
            return false;

        return EsGerenteEnLugarYFecha(zonas, idCompania, idGerente, idLugarVenta, fechaVenta)
               && EsComisionaEnLugarYFecha(zonas, idCompania, idVendedorVenta, idLugarVenta, fechaVenta);
    }

    /// <summary>
    /// Hunter: la venta cuenta como equipo del gerente si el vendedor tiene COMISIONA o VENDEDOR en el mismo lugar y fecha (además del gerente en rol GERENTE).
    /// </summary>
    internal static bool VentaCuentaComoEquipoDeGerenteHunter(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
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
    /// La venta es propia del gerente mientras ejerce como gerente en ese lugar y fecha.
    /// </summary>
    internal static bool VentaCuentaComoPropioGerenteEnRolGerente(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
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
    /// Solape entre el intervalo del reporte [inicio, fin) y la vigencia de la fila.
    /// </summary>
    internal static bool IntervaloReporteSolapaFila(
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte,
        ZonificacionVentaLectura z)
    {
        var inicioZ = z.FechaInicioCambio ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Unspecified);
        var finZ = z.FechaFinCambio ?? DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Unspecified);
        return inicioZ < fechaFinReporte && finZ > fechaInicioReporte;
    }

    /// <summary>
    /// Obtiene los IdUsuario distintos con COMISIONA en los mismos lugares donde el gerente tuvo rol GERENTE solapando el período del reporte.
    /// </summary>
    internal static HashSet<Guid> ObtenerComisionadosEnEquipoDeGerente(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        var lugaresGerente = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idGerente || !z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            lugaresGerente.Add(z.IdLugar);
        }

        var comisionados = new HashSet<Guid>();
        if (lugaresGerente.Count == 0)
            return comisionados;

        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario == idGerente || !z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!lugaresGerente.Contains(z.IdLugar))
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            comisionados.Add(z.IdUsuario);
        }

        return comisionados;
    }

    /// <summary>
    /// Hunter: usuarios distintos con COMISIONA o VENDEDOR en los mismos lugares donde el gerente tuvo rol GERENTE solapando el período del reporte.
    /// </summary>
    internal static HashSet<Guid> ObtenerEquipoGerenteHunter(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        var lugaresGerente = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idGerente || !z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            lugaresGerente.Add(z.IdLugar);
        }

        var equipo = new HashSet<Guid>();
        if (lugaresGerente.Count == 0)
            return equipo;

        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario == idGerente || !z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!lugaresGerente.Contains(z.IdLugar))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            var tieneComisiona = CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona);
            var tieneVendedor = CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilVendedor);
            if (tieneComisiona || tieneVendedor)
                equipo.Add(z.IdUsuario);
        }

        return equipo;
    }

    /// <summary>
    /// Hunter: <c>ConPresupuesto</c> para vendedor según zonificación en el período del reporte (VENDEDOR → sin presupuesto; COMISIONA → con presupuesto; si no aplica, null).
    /// </summary>
    internal static bool? ResolverConPresupuestoHunterVendedor(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idUsuario,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        var tieneVendedor = false;
        var tieneComisiona = false;
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario || !z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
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
    /// Cuenta comisionados distintos en el equipo del gerente en el período (misma definición que <see cref="ObtenerComisionadosEnEquipoDeGerente"/>).
    /// </summary>
    internal static int ContarComisionadosEnEquipoDeGerente(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idGerente,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        return ObtenerComisionadosEnEquipoDeGerente(zonas, idCompania, idGerente, fechaInicioReporte, fechaFinReporte).Count;
    }
}
