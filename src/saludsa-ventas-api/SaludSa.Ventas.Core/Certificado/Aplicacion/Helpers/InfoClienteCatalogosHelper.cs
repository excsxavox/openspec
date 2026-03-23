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
    /// MapaNacionalidades se usa para resolver IdCatNacionalidad a label en datos generales.
    /// MapaPaises es el catálogo PAISES (países) para opcionesSelects.paises; no confundir con NACIONALIDADES.
    /// CatalogoTipoDireccion es el maestro TIPO_DIRECCION (DOMICILIO, LABORAL); se usa para resolver <c>ClienteDireccion.IdCatTipoDireccion</c> cuando es GUID.
    /// </summary>
    public sealed record CatalogosParaInfo(
        IReadOnlyDictionary<string, string> MapaProvincias,
        IReadOnlyDictionary<string, string> MapaCiudades,
        IReadOnlyDictionary<string, string> MapaGeneros,
        IReadOnlyDictionary<string, string> MapaEstadosCiviles,
        IReadOnlyDictionary<string, string> MapaNacionalidades,
        IReadOnlyDictionary<string, string> MapaPaises,
        IReadOnlyDictionary<string, string> MapaTiposContacto,
        CatalogoCompleto? CatalogoTipoDireccion = null);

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
    /// Normaliza el código de tipo de dirección (misma lógica que en <see cref="ConstruirMapaDesdeCatalogo"/>).
    /// </summary>
    /// <param name="codigoVariableODescripcion">Código de variable o texto de descripción.</param>
    /// <returns>Cadena normalizada en mayúsculas sin prefijos típicos de Affinity.</returns>
    public static string NormalizarCodigoTipoDireccion(string? codigoVariableODescripcion)
    {
        return (codigoVariableODescripcion ?? string.Empty).Trim().ToUpperInvariant()
            .Replace("@", string.Empty).Replace("prm", string.Empty).Replace("_", string.Empty);
    }

    /// <summary>
    /// Obtiene códigos normalizados candidatos desde el detalle del catálogo (por GUID o código en BD).
    /// Incluye <see cref="CatalogoVariable.CodigoVariable"/> y <see cref="CatalogoVariable.Descripcion"/> para que
    /// etiquetas como "Domicilio" clasifiquen aunque el código técnico sea otro (p. ej. migración).
    /// </summary>
    /// <param name="catalogo">Catálogo TIPO_DIRECCION (o equivalente).</param>
    /// <param name="idCatTipoDireccion">Valor en <c>ClienteDireccion.IdCatTipoDireccion</c>.</param>
    /// <returns>Lista de cadenas normalizadas distintas; vacía si no hay detalle.</returns>
    public static IReadOnlyList<string> ResolverCodigosTipoDireccionNormalizados(
        CatalogoCompleto? catalogo,
        string? idCatTipoDireccion)
    {
        var variable = BuscarVariableTipoDireccionEnCatalogo(catalogo, idCatTipoDireccion);
        if (variable == null)
        {
            return Array.Empty<string>();
        }

        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lista = new List<string>(2);
        foreach (var raw in new[] { variable.CodigoVariable, variable.Descripcion })
        {
            var n = NormalizarCodigoTipoDireccion(raw);
            if (string.IsNullOrEmpty(n) || !vistos.Add(n))
            {
                continue;
            }

            lista.Add(n);
        }

        return lista;
    }

    /// <summary>
    /// Obtiene el código de variable normalizado almacenado en <paramref name="idCatTipoDireccion"/>
    /// (GUID de detalle o código), usando el catálogo TIPO_DIRECCION.
    /// Si <c>CodigoVariable</c> viene vacío, se intenta con <c>Descripcion</c>.
    /// </summary>
    /// <param name="catalogo">Catálogo TIPO_DIRECCION (o equivalente).</param>
    /// <param name="idCatTipoDireccion">Valor en <c>ClienteDireccion.IdCatTipoDireccion</c>.</param>
    /// <returns>Código normalizado (p. ej. DOMICILIO, LABORAL) o <see langword="null"/> si no se resuelve.</returns>
    public static string? ResolverCodigoTipoDireccionNormalizado(CatalogoCompleto? catalogo, string? idCatTipoDireccion)
    {
        var codigos = ResolverCodigosTipoDireccionNormalizados(catalogo, idCatTipoDireccion);
        return codigos.Count > 0 ? codigos[0] : null;
    }

    /// <summary>
    /// Localiza el detalle del catálogo de tipo de dirección por GUID o por código normalizado.
    /// </summary>
    private static CatalogoVariable? BuscarVariableTipoDireccionEnCatalogo(
        CatalogoCompleto? catalogo,
        string? idCatTipoDireccion)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoDireccion) || catalogo?.Variables == null || catalogo.Variables.Count == 0)
        {
            return null;
        }

        var texto = idCatTipoDireccion.Trim();
        if (Guid.TryParse(texto, out var guid))
        {
            var porGuid = catalogo.Variables.FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guid);
            if (porGuid != null)
            {
                return porGuid;
            }
        }

        var claveNorm = NormalizarCodigoTipoDireccion(texto);
        if (string.IsNullOrEmpty(claveNorm))
        {
            return null;
        }

        return catalogo.Variables.FirstOrDefault(v =>
            v.EstaActiva &&
            NormalizarCodigoTipoDireccion(v.CodigoVariable) == claveNorm);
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
    /// Nombres de catálogos normalizados: si una variable tiene CodigoVariable igual al nombre del catálogo, se usa Id como value.
    /// Evita opciones con value "generos" u otros códigos de catálogo incorrectos.
    /// </summary>
    private static readonly HashSet<string> NombresCatalogoReservados = new(StringComparer.OrdinalIgnoreCase)
    {
        "generos", "provincias", "ciudades", "estadosciviles", "nacionalidades", "paises", "tipocontacto", "tipo_contacto"
    };

    /// <summary>
    /// Mapea un catálogo a opciones de select (solo variables activas).
    /// Prioriza IdCatalogoDetalles (GUID) como value cuando existe, para que el front solo reciba ids y coincida con contratante.
    /// </summary>
    public static List<OpcionSelectDto> MapearCatalogoAOpciones(CatalogoCompleto? catalogo)
    {
        if (catalogo == null || catalogo.Variables == null)
        {
            return new List<OpcionSelectDto>();
        }

        return catalogo.Variables
            .Where(v => v.EstaActiva)
            .Select(v =>
            {
                var rawNorm = (v.CodigoVariable ?? string.Empty).Trim().ToLowerInvariant()
                    .Replace("@", string.Empty).Replace("prm", string.Empty);
                var codigoNormSinGuion = rawNorm.Replace("_", string.Empty);
                var usarId = (v.IdCatalogoDetalles.HasValue && v.IdCatalogoDetalles.Value != Guid.Empty)
                    || string.IsNullOrWhiteSpace(rawNorm)
                    || NombresCatalogoReservados.Contains(codigoNormSinGuion);
                string value;
                if (usarId && v.IdCatalogoDetalles.HasValue && v.IdCatalogoDetalles.Value != Guid.Empty)
                {
                    value = v.IdCatalogoDetalles.Value.ToString("D").ToLowerInvariant();
                }
                else
                {
                    value = !string.IsNullOrWhiteSpace(rawNorm)
                        ? rawNorm
                        : (v.IdCatalogoDetalles?.ToString() ?? string.Empty);
                }

                return new OpcionSelectDto
                {
                    Value = value,
                    Label = v.Descripcion ?? string.Empty
                };
            })
            .ToList();
    }

    /// <summary>
    /// Deja solo opciones cuyo value es un GUID y una por label (evita duplicados por código corto).
    /// Así el front recibe solo ids y el valor del contratante (GUID) coincide con las opciones.
    /// </summary>
    public static List<OpcionSelectDto> FiltrarSoloOpcionesConId(List<OpcionSelectDto> opciones)
    {
        if (opciones == null || opciones.Count == 0)
        {
            return new List<OpcionSelectDto>();
        }

        return opciones
            .Where(o => Guid.TryParse(o.Value, out _))
            .GroupBy(o => o.Label ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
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
