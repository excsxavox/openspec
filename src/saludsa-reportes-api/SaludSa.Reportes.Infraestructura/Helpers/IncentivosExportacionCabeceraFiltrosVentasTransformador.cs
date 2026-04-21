using Reportes.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Transforma el diccionario de filtros que arma Ventas (<c>IncentivosPorAgenciaFiltrosExportacionHelper</c>)
/// para las cabeceras de Excel de exportación «consultar + consultar-total» en Reportes.
/// </summary>
internal static class IncentivosExportacionCabeceraFiltrosVentasTransformador
{
    /// <summary>Misma clave que en Ventas (cabecera Excel).</summary>
    internal const string ClaveFiltroCabeceraIdTenantVentas = "Id tenant";

    /// <summary>Misma clave que en Ventas (cabecera Excel).</summary>
    internal const string ClaveFiltroCabeceraIdLugarVentas = "Id lugar";

    /// <summary>Etiqueta mostrada en cabecera: rutas de zonificación en lugar de GUIDs de lugar.</summary>
    internal const string ClaveFiltroCabeceraZonificacion = "Zonificación";

    private static readonly (string ClaveVentas, string ClaveResolver)[] MapeoZonificacionVentasParaResolver =
    [
        ("Región", "region"),
        ("Zona", "zona"),
        ("Agencia", "agencia"),
    ];

    /// <summary>
    /// Omite identificadores internos (<c>Id tenant</c>, <c>Id compañía</c>, <c>Id affinity</c>, <c>Seleccionado todos</c>),
    /// reemplaza <c>Id lugar</c> por la zonificación de lugares (gRPC Usuarios) y resuelve <c>Región</c>, <c>Zona</c> y <c>Agencia</c>
    /// vía <see cref="IResolverNombresFiltrosServicio"/> (IdAffinity en base Usuarios, no Fabric).
    /// </summary>
    /// <param name="filtrosVentas">Diccionario deserializado desde <c>FiltrosJson</c> del bundle de Ventas.</param>
    /// <param name="usuariosGrpc">Cliente gRPC Usuarios (lugares y zonas por GUID / IdAffinity).</param>
    /// <param name="resolverNombresFiltros">Resolución de IdAffinity de zonificación a nombres.</param>
    /// <param name="logger">Logger.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nuevo diccionario para filtros verticales de cabecera en Excel.</returns>
    internal static async Task<Dictionary<string, string>> PrepararFiltrosCabeceraAsync(
        Dictionary<string, string> filtrosVentas,
        IUsuariosGrpcClient usuariosGrpc,
        IResolverNombresFiltrosServicio resolverNombresFiltros,
        ILoggerPort logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtrosVentas);
        ArgumentNullException.ThrowIfNull(usuariosGrpc);
        ArgumentNullException.ThrowIfNull(resolverNombresFiltros);
        ArgumentNullException.ThrowIfNull(logger);

        if (filtrosVentas.Count == 0)
        {
            return [];
        }

        var resultado = new Dictionary<string, string>(filtrosVentas.Count, StringComparer.Ordinal);
        string? valorIdLugar = null;
        foreach (var kv in filtrosVentas)
        {
            if (EsClaveExcluidaCabeceraIncentivos(kv.Key))
            {
                continue;
            }

            if (EsClaveIdLugarCabecera(kv.Key))
            {
                valorIdLugar ??= kv.Value;
                continue;
            }

            resultado[kv.Key] = kv.Value;
        }

        if (!string.IsNullOrWhiteSpace(valorIdLugar))
        {
            var ids = ParsearIdentificadoresSeparadosPorComa(valorIdLugar);
            if (ids.Count > 0)
            {
                var textoZona = await IncentivosPuntosCabeceraLugaresResolver
                    .ResolverTextoZonificacionLugaresParaCabeceraAsync(
                        usuariosGrpc,
                        ids,
                        logger,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(textoZona))
                {
                    resultado[ClaveFiltroCabeceraZonificacion] = textoZona;
                }
            }
        }

        await ResolverZonificacionIdAffinityEnResultadoAsync(resultado, resolverNombresFiltros, cancellationToken)
            .ConfigureAwait(false);

        return resultado;
    }

    private static async Task ResolverZonificacionIdAffinityEnResultadoAsync(
        Dictionary<string, string> resultado,
        IResolverNombresFiltrosServicio resolver,
        CancellationToken cancellationToken)
    {
        var sub = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (claveVentas, claveResolver) in MapeoZonificacionVentasParaResolver)
        {
            if (resultado.TryGetValue(claveVentas, out var v) && !string.IsNullOrWhiteSpace(v))
            {
                sub[claveResolver] = v;
            }
        }

        if (sub.Count == 0)
        {
            return;
        }

        var resuelto = await resolver.ResolverNombresZonificacionAsync(sub, cancellationToken).ConfigureAwait(false);
        foreach (var (claveVentas, claveResolver) in MapeoZonificacionVentasParaResolver)
        {
            if (resuelto.TryGetValue(claveResolver, out var nombre)
                && !string.IsNullOrWhiteSpace(nombre)
                && resultado.ContainsKey(claveVentas))
            {
                resultado[claveVentas] = nombre;
            }
        }
    }

    private static bool EsClaveExcluidaCabeceraIncentivos(string clave)
    {
        if (EsClaveIdTenantCabecera(clave))
        {
            return true;
        }

        if (EsClaveIdLugarCabecera(clave))
        {
            return true;
        }

        if (string.Equals(clave, "Id compañía", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(clave, "Id affinity", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(clave, "Seleccionado todos", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsClaveIdTenantCabecera(string clave) =>
        string.Equals(clave, ClaveFiltroCabeceraIdTenantVentas, StringComparison.OrdinalIgnoreCase);

    private static bool EsClaveIdLugarCabecera(string clave) =>
        string.Equals(clave, ClaveFiltroCabeceraIdLugarVentas, StringComparison.OrdinalIgnoreCase);

    private static List<string> ParsearIdentificadoresSeparadosPorComa(string texto)
    {
        return texto
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .ToList();
    }
}
