using SaludSa.IncentivoFunction.Domain.Entidades;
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
    /// Indica si la carga de <c>ZonificacionVenta</c> debe añadir en SQL un filtro por <c>CodigoPerfil</c>
    /// (filas que mencionen GERENTE, COMISIONA o VENDEDOR) según el código de perfil del informe.
    /// Si el perfil no reconoce esos roles de incentivos, se omiten filas por código y solo aplica el recorte por fechas.
    /// </summary>
    /// <param name="codigoPerfilInforme">Valor enviado por la Function/API en el filtro de consulta.</param>
    internal static bool DebeFiltrarPorCodigoPerfilEnConsultaZonificacion(string? codigoPerfilInforme)
    {
        if (string.IsNullOrWhiteSpace(codigoPerfilInforme))
            return false;

        return CodigoContienePerfil(codigoPerfilInforme, CodigoPerfilGerente)
               || CodigoContienePerfil(codigoPerfilInforme, CodigoPerfilComisiona)
               || CodigoContienePerfil(codigoPerfilInforme, CodigoPerfilVendedor);
    }

    /// <summary>
    /// Indica si la fila de zonificación describe solo rol GERENTE (sin COMISIONA ni VENDEDOR en el mismo código).
    /// En informes vistos como COMISIONA/VENDEDOR no deben usarse para ampliar la lista de usuarios ni mezclar gerentes.
    /// </summary>
    /// <param name="z">Fila de lectura de zonificación.</param>
    /// <returns><c>true</c> si el código contiene GERENTE y no contiene COMISIONA ni VENDEDOR.</returns>
    internal static bool FilaZonificacionEsExclusivamenteGerente(ZonificacionVentaLectura z) =>
        CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente)
        && !CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilComisiona)
        && !CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilVendedor);

    /// <summary>
    /// Indica si la fila debe usarse al inferir vendedores desde zonificación (informe solo con lugares):
    /// alineado al filtro SQL de <c>CodigoPerfil</c> cuando el perfil del informe es de incentivos.
    /// </summary>
    internal static bool FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(
        ZonificacionVentaLectura z,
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
    /// Obtiene los <c>IdUsuario</c> distintos con filas de zonificación vigentes en el período, en los lugares dados,
    /// respetando el criterio de perfil del informe.
    /// </summary>
    internal static HashSet<Guid> ObtenerIdsUsuarioPorLugaresYPerfilInforme(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte,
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
            if (!z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            if (!FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(z, codigoPerfilInforme))
                continue;
            if (z.IdUsuario != Guid.Empty)
                resultado.Add(z.IdUsuario);
        }

        return resultado;
    }

    /// <summary>
    /// Obtiene los <c>IdUsuario</c> que tienen rol GERENTE en zonificación, vigentes en el período, en los lugares indicados.
    /// Sirve cuando el informe es de perfil GERENTE pero no se envió lista explícita de gerentes (solo lugares).
    /// </summary>
    internal static HashSet<Guid> ObtenerIdsGerentesPorLugaresEnPeriodo(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        IReadOnlyList<Guid> idsLugares,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        var lugaresSet = idsLugares.Where(x => x != Guid.Empty).ToHashSet();
        if (lugaresSet.Count == 0)
            return new HashSet<Guid>();

        var resultado = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || !lugaresSet.Contains(z.IdLugar))
                continue;
            if (!z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            if (z.IdUsuario != Guid.Empty)
                resultado.Add(z.IdUsuario);
        }

        return resultado;
    }

    /// <summary>
    /// Obtiene los <c>IdLugar</c> distintos donde el usuario tiene rol GERENTE en zonificación, vigente en el período del informe.
    /// </summary>
    /// <param name="zonas">Filas de zonificación ya cargadas.</param>
    /// <param name="idCompania">Compañía del informe.</param>
    /// <param name="idUsuario">Usuario (gerente) a evaluar.</param>
    /// <param name="fechaInicioReporte">Inicio del período (inclusive).</param>
    /// <param name="fechaFinReporte">Fin del período (exclusive).</param>
    /// <returns>Lista ordenada de identificadores de lugar; vacía si no aplica.</returns>
    internal static List<Guid> ObtenerIdsLugaresDondeUsuarioEsGerenteEnPeriodo(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idUsuario,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        if (idUsuario == Guid.Empty)
            return new List<Guid>();

        var resultado = new HashSet<Guid>();
        foreach (var z in zonas)
        {
            if (z.IdCompania != idCompania || z.IdUsuario != idUsuario)
                continue;
            if (!z.Activo || z.FechaEliminacion.HasValue)
                continue;
            if (!CodigoContienePerfil(z.CodigoPerfil, CodigoPerfilGerente))
                continue;
            if (!IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                continue;
            if (z.IdLugar != Guid.Empty)
                resultado.Add(z.IdLugar);
        }

        return resultado.OrderBy(static x => x).ToList();
    }

    /// <summary>
    /// Resuelve el <c>IdPerfil</c> de <c>ZonificacionVenta</c> para el usuario en el período del informe:
    /// primera fila activa, solapada, con <c>IdPerfil</c> no vacío (orden por <c>IdZonificacionVenta</c>).
    /// </summary>
    internal static Guid? ResolverIdPerfilDesdeZonificacionParaUsuario(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idUsuario,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        if (idUsuario == Guid.Empty)
            return null;

        return zonas
            .Where(static z => z.Activo && !z.FechaEliminacion.HasValue)
            .Where(z => z.IdCompania == idCompania && z.IdUsuario == idUsuario)
            .Where(z => z.IdPerfil.HasValue && z.IdPerfil.Value != Guid.Empty)
            .Where(z => IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
            .OrderBy(static z => z.IdZonificacionVenta)
            .Select(static z => z.IdPerfil)
            .FirstOrDefault();
    }

    /// <summary>
    /// A partir de los GUID de lugares separados por coma (orden del agregado de ventas), arma la lista tipada con
    /// fechas desde <c>ZonificacionVenta</c> (primera fila solapada al período, orden <c>IdZonificacionVenta</c>; sin filtrar por <c>Activo</c>).
    /// </summary>
    /// <param name="zonas">Filas de zonificación cargadas.</param>
    /// <param name="idCompania">Compañía del informe.</param>
    /// <param name="idUsuario">Usuario de la fila de detalle.</param>
    /// <param name="idLugaresGuidsSeparadosPorComa">Salida intermedia del detalle: GUID separados por coma.</param>
    /// <param name="fechaInicioReporte">Inicio del período del informe.</param>
    /// <param name="fechaFinReporte">Fin exclusivo del período.</param>
    /// <returns>Lista en el mismo orden que los GUID; vacía si no hay lugares parseables.</returns>
    internal static List<LugarVigenciaZonificacionInternacional> ConstruirLugaresConVigenciaZonificacionInternacional(
        IReadOnlyList<ZonificacionVentaLectura> zonas,
        Guid idCompania,
        Guid idUsuario,
        string? idLugaresGuidsSeparadosPorComa,
        DateTime fechaInicioReporte,
        DateTime fechaFinReporte)
    {
        if (idUsuario == Guid.Empty || string.IsNullOrWhiteSpace(idLugaresGuidsSeparadosPorComa))
            return new List<LugarVigenciaZonificacionInternacional>();

        var ordenLugares = new List<Guid>();
        foreach (var parte in idLugaresGuidsSeparadosPorComa.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(parte, out var idLugar) && idLugar != Guid.Empty)
                ordenLugares.Add(idLugar);
        }

        if (ordenLugares.Count == 0)
            return new List<LugarVigenciaZonificacionInternacional>();

        var items = new List<LugarVigenciaZonificacionInternacional>(ordenLugares.Count);
        foreach (var idLugar in ordenLugares)
        {
            var fila = zonas
                .Where(z => z.IdCompania == idCompania && z.IdUsuario == idUsuario && z.IdLugar == idLugar)
                .Where(static z => z.FechaEliminacion == null)
                .Where(z => IntervaloReporteSolapaFila(fechaInicioReporte, fechaFinReporte, z))
                .OrderBy(static z => z.IdZonificacionVenta)
                .FirstOrDefault();

            items.Add(new LugarVigenciaZonificacionInternacional
            {
                IdLugar = idLugar,
                FechaInicioCambio = fila?.FechaInicioCambio,
                FechaFinCambio = fila?.FechaFinCambio
            });
        }

        return items;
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
    /// Internacional (HU gerente): asesores de la agencia para el promedio — usuarios distintos con COMISIONA o VENDEDOR
    /// en algún <c>IdLugar</c> donde el gerente tiene rol GERENTE en el período del informe. No incluye al gerente.
    /// El denominador del promedio es <c>Count</c> de este conjunto (0 si no hay asesores).
    /// </summary>
    internal static List<Guid> ObtenerAsesoresAgenciaGerenteParaPromedioInternacional(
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

        var asesores = new HashSet<Guid>();
        if (lugaresGerente.Count == 0)
            return new List<Guid>();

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
                asesores.Add(z.IdUsuario);
        }

        return asesores.OrderBy(x => x).ToList();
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
