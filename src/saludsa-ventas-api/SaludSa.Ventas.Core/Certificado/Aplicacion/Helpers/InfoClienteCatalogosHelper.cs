using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para construcción de mapas desde catálogos y resolución de descripciones en el flujo de información del cliente.
/// </summary>
public static class InfoClienteCatalogosHelper
{
    /// <summary>
    /// Catálogos precargados para evitar múltiples llamadas al servicio (provincias, ciudades, géneros, etc.).
    /// </summary>
    public sealed record CatalogosParaInfo(
        IReadOnlyDictionary<string, string> MapaProvincias,
        IReadOnlyDictionary<string, string> MapaCiudades,
        IReadOnlyDictionary<string, string> MapaGeneros,
        IReadOnlyDictionary<string, string> MapaEstadosCiviles,
        IReadOnlyDictionary<string, string> MapaNacionalidades,
        IReadOnlyDictionary<string, string> MapaTiposContacto);

    /// <summary>
    /// Construye un diccionario id/código → descripción desde un catálogo (por GUID y por código normalizado).
    /// </summary>
    public static Dictionary<string, string> ConstruirMapaDesdeCatalogo(CatalogoCompleto? catalogo)
    {
        if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return new Dictionary<string, string>(0, StringComparer.OrdinalIgnoreCase);
        }

        var comparer = StringComparer.OrdinalIgnoreCase;
        var pares = catalogo.Variables
            .Where(x => x.EstaActiva && !string.IsNullOrWhiteSpace(x.Descripcion))
            .SelectMany(v =>
            {
                var lista = new List<(string Clave, string Valor)>();
                if (v.IdCatalogoDetalles.HasValue && v.IdCatalogoDetalles.Value != Guid.Empty)
                {
                    lista.Add((v.IdCatalogoDetalles.Value.ToString(), v.Descripcion!));
                }

                var codigoNorm = (v.CodigoVariable ?? string.Empty).Trim().ToUpperInvariant()
                    .Replace("@", string.Empty).Replace("prm", string.Empty).Replace("_", string.Empty);
                if (!string.IsNullOrEmpty(codigoNorm))
                {
                    lista.Add((codigoNorm, v.Descripcion!));
                }

                return lista;
            });

        return pares
            .GroupBy(p => p.Clave, comparer)
            .ToDictionary(g => g.Key, g => g.Last().Valor, comparer);
    }

    /// <summary>
    /// Resuelve la descripción desde un mapa por código o GUID (con normalización de código Affinity).
    /// </summary>
    public static string? ResolverNombreDesdeMapa(string? codigo, IReadOnlyDictionary<string, string> mapa)
    {
        if (string.IsNullOrWhiteSpace(codigo) || mapa.Count == 0)
        {
            return null;
        }

        if (mapa.TryGetValue(codigo.Trim(), out var desc))
        {
            return desc;
        }

        var codigoNorm = codigo.Trim().ToUpperInvariant()
            .Replace("@", string.Empty).Replace("prm", string.Empty).Replace("_", string.Empty);
        return mapa.TryGetValue(codigoNorm, out var d) ? d : null;
    }

    /// <summary>
    /// Obtiene la descripción de una variable desde un catálogo ya cargado (por GUID o por código normalizado).
    /// </summary>
    public static string? ResolverDescripcionDesdeCatalogo(CatalogoCompleto? catalogo, string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo) || catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return null;
        }

        if (Guid.TryParse(codigo, out var guid))
        {
            var porGuid = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guid);
            if (porGuid != null)
            {
                return porGuid.Descripcion;
            }
        }

        var mapa = ConstruirMapaDesdeCatalogo(catalogo);
        return ResolverNombreDesdeMapa(codigo, mapa);
    }

    /// <summary>
    /// Mapea un diccionario clave-descripción a lista de opciones para selects.
    /// </summary>
    public static List<OpcionSelectDto> MapearMapaAOpciones(IReadOnlyDictionary<string, string> mapa)
    {
        return mapa
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && !kv.Key.Equals(kv.Value, StringComparison.OrdinalIgnoreCase))
            .Select(kv => new OpcionSelectDto
            {
                Value = kv.Key.ToLowerInvariant().Replace("@", string.Empty).Replace("prm", string.Empty),
                Label = kv.Value
            })
            .DistinctBy(o => o.Value)
            .ToList();
    }

    /// <summary>
    /// Mapea un catálogo a opciones de select (solo variables activas).
    /// </summary>
    public static List<OpcionSelectDto> MapearCatalogoAOpciones(CatalogoCompleto? catalogo)
    {
        if (catalogo == null || catalogo.Variables == null)
        {
            return new List<OpcionSelectDto>();
        }

        return catalogo.Variables
            .Where(v => v.EstaActiva)
            .Select(v => new OpcionSelectDto
            {
                Value = (v.CodigoVariable ?? string.Empty).ToLowerInvariant().Replace("@", string.Empty).Replace("prm", string.Empty),
                Label = v.Descripcion ?? string.Empty
            })
            .ToList();
    }

    /// <summary>
    /// Genera tipos de teléfono basándose en códigos de área comunes de Ecuador.
    /// Celular usa valor "09" (formato 09XXXXXXXX).
    /// </summary>
    public static List<OpcionSelectDto> GenerarTiposTelefono()
    {
        return new List<OpcionSelectDto>
        {
            new OpcionSelectDto { Value = "09", Label = "09 - Celular" },
            new OpcionSelectDto { Value = "02-pichincha", Label = "02 - Pichincha" },
            new OpcionSelectDto { Value = "03-azuay", Label = "03 - Azuay" },
            new OpcionSelectDto { Value = "04-guayas", Label = "04 - Guayas" },
            new OpcionSelectDto { Value = "05-otros", Label = "05 - Otros" }
        };
    }
}
