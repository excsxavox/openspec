using SaludSa.Compartido.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Partición de <c>perfiles</c> por rol y resolución de <see cref="Guid"/> de Nexsa para filtrar <c>ZonificacionVenta</c>.
/// </summary>
public static class IncentivosVentasPerfilesZonificacionHelper
{
    /// <summary>
    /// Indica si el código de perfil del informe (raíz) incluye el flujo gerente.
    /// </summary>
    public static bool RaizIncluyeFlujoGerente(string? codigoPerfilRaiz) =>
        IncentivosVentasZonificacionHelper.CodigoContienePerfil(
            codigoPerfilRaiz,
            IncentivosVentasZonificacionHelper.CodigoPerfilGerente);

    /// <summary>
    /// Indica si el código de perfil del informe (raíz) incluye el flujo vendedor.
    /// </summary>
    public static bool RaizIncluyeFlujoVendedor(string? codigoPerfilRaiz) =>
        IncentivosVentasZonificacionHelper.CodigoContienePerfil(
            codigoPerfilRaiz,
            IncentivosVentasZonificacionHelper.CodigoPerfilVendedor);

    /// <summary>
    /// Deja los elementos cuyo <c>codigoPerfil</c> contiene el token (p. ej. GERENTE o VENDEDOR).
    /// </summary>
    public static List<PerfilIncentivoExportacionEntrada> FiltrarPerfilesPorTokenRol(
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        string tokenRol)
    {
        ArgumentNullException.ThrowIfNull(perfiles);
        if (string.IsNullOrWhiteSpace(tokenRol))
            throw new ArgumentException("El token de rol no puede estar vacío.", nameof(tokenRol));

        return perfiles
            .Where(p => IncentivosVentasZonificacionHelper.CodigoContienePerfil(p.CodigoPerfil, tokenRol))
            .ToList();
    }

    /// <summary>
    /// Conjunto distinto de <see cref="PerfilIncentivoExportacionEntrada.IdPerfil"/> de la sublista.
    /// </summary>
    public static HashSet<Guid> ObtenerIdsPerfilDesdePerfiles(IReadOnlyList<PerfilIncentivoExportacionEntrada> sublista)
    {
        ArgumentNullException.ThrowIfNull(sublista);
        var set = new HashSet<Guid>();
        foreach (var p in sublista)
        {
            if (p.IdPerfil != Guid.Empty)
                set.Add(p.IdPerfil);
        }

        return set;
    }

    /// <summary>
    /// Resuelve los ids de perfil permitidos para zonificación según la raíz y la lista completa.
    /// Si la raíz no indica gerente ni vendedor, se usan todos los ids de <paramref name="perfiles"/>.
    /// Si indica ambos flujos, unión de ids de sublistas gerente y vendedor (p. ej. una sola carga en incentivos por puntos;
    /// el resumen Hunter puede ejecutar dos pasadas con subconjuntos distintos antes de unir filas).
    /// </summary>
    public static HashSet<Guid>? ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
        IReadOnlyList<PerfilIncentivoExportacionEntrada>? perfiles,
        string? codigoPerfilRaiz)
    {
        if (perfiles is null || perfiles.Count == 0)
            return null;

        var flujoGerente = RaizIncluyeFlujoGerente(codigoPerfilRaiz);
        var flujoVendedor = RaizIncluyeFlujoVendedor(codigoPerfilRaiz);
        if (flujoGerente && flujoVendedor)
        {
            var union = new HashSet<Guid>();
            union.UnionWith(ObtenerIdsPerfilDesdePerfiles(FiltrarPerfilesPorTokenRol(
                perfiles,
                IncentivosVentasZonificacionHelper.CodigoPerfilGerente)));
            union.UnionWith(ObtenerIdsPerfilDesdePerfiles(FiltrarPerfilesPorTokenRol(
                perfiles,
                IncentivosVentasZonificacionHelper.CodigoPerfilVendedor)));
            return union.Count == 0 ? null : union;
        }

        if (flujoGerente)
        {
            var soloGerente = ObtenerIdsPerfilDesdePerfiles(FiltrarPerfilesPorTokenRol(
                perfiles,
                IncentivosVentasZonificacionHelper.CodigoPerfilGerente));
            return soloGerente.Count == 0 ? null : soloGerente;
        }

        if (flujoVendedor)
        {
            var soloVendedor = ObtenerIdsPerfilDesdePerfiles(FiltrarPerfilesPorTokenRol(
                perfiles,
                IncentivosVentasZonificacionHelper.CodigoPerfilVendedor));
            return soloVendedor.Count == 0 ? null : soloVendedor;
        }

        var todos = ObtenerIdsPerfilDesdePerfiles(perfiles);
        return todos.Count == 0 ? null : todos;
    }

    /// <summary>
    /// Mensaje de validación si la raíz exige un flujo pero no hay ningún ítem en <c>perfiles</c> con ese rol.
    /// </summary>
    public static string? ObtenerMensajeErrorSiNingunPerfilParaFlujosActivos(
        IReadOnlyList<PerfilIncentivoExportacionEntrada> perfiles,
        string? codigoPerfilRaiz)
    {
        ArgumentNullException.ThrowIfNull(perfiles);

        if (RaizIncluyeFlujoGerente(codigoPerfilRaiz)
            && FiltrarPerfilesPorTokenRol(perfiles, IncentivosVentasZonificacionHelper.CodigoPerfilGerente).Count == 0)
        {
            return "El código de perfil del informe incluye GERENTE pero ningún elemento en 'perfiles' tiene rol GERENTE " +
                   "(por ejemplo GERENTE o GERENTE,COMISIONA).";
        }

        if (RaizIncluyeFlujoVendedor(codigoPerfilRaiz)
            && FiltrarPerfilesPorTokenRol(perfiles, IncentivosVentasZonificacionHelper.CodigoPerfilVendedor).Count == 0)
        {
            return "El código de perfil del informe incluye VENDEDOR pero ningún elemento en 'perfiles' tiene rol VENDEDOR " +
                   "(por ejemplo VENDEDOR o VENDEDOR,COMISIONA).";
        }

        return null;
    }
}
