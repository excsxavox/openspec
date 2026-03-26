using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using System.Text.Json;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear materiales de estructura desde DetalleEstructura al catálogo de Affinity
/// Reduce la complejidad cognitiva y elimina duplicación de código
/// </summary>
public static class MaterialesEstructuraHelper
{
    private const string NombreMaterialHormigon = "HORMIGON";
    private const string NombreMaterialMetalica = "METALICA";
    private const string NombreMaterialMadera = "MADERA";
    private const string NombreMaterialLadrilloBloque = "LADRILLO / BLOQUE";
    private const string NombreMaterialLadrillo = "LADRILLO";
    private const string NombreMaterialBloque = "BLOQUE";
    private const string NombreMaterialEternit = "ETERNIT";
    private const string MensajeLogMaterialLadrilloBloque = "LADRILLO/BLOQUE";

    private static readonly JsonSerializerOptions JsonOptionsCaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Mapea los materiales desde el DetalleEstructura al catálogo de materiales
    /// </summary>
    public static HashSet<int> MapearMaterialesDesdeDetalleEstructura(
        List<DetalleEstructuraItemDto> detalleEstructura,
        List<MaterialCatalogoDto> materialesCatalogo,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(detalleEstructura);
        ArgumentNullException.ThrowIfNull(materialesCatalogo);
        ArgumentNullException.ThrowIfNull(loggerEventGrid);

        var materialesIds = new HashSet<int>();

        loggerEventGrid.Info(
            "Procesando DetalleEstructura para mapear materiales",
            new Dictionary<string, string>
            {
                { "TotalPartes", detalleEstructura.Count.ToString() },
                { "TotalMaterialesCatalogo", materialesCatalogo.Count.ToString() },
                { "MaterialesCatalogo", string.Join(", ", materialesCatalogo.Select(m => $"{m.Name}({m.Id})")) }
            });

        foreach (var parte in detalleEstructura)
        {
            LogParteDetalleEstructura(parte, loggerEventGrid);
            var idsParte = MapearMaterialesDeParte(parte, materialesCatalogo, loggerEventGrid);
            foreach (var id in idsParte)
            {
                materialesIds.Add(id);
            }
        }

        return materialesIds;
    }

    /// <summary>
    /// Deserializa el catálogo de materiales desde JSON cuando la respuesta directa falla
    /// </summary>
    public static List<MaterialCatalogoDto>? DeserializarCatalogoMaterialesDesdeJson(
        string datosJson,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(loggerEventGrid);

        if (string.IsNullOrWhiteSpace(datosJson))
        {
            return null;
        }

        try
        {
            var materialesCatalogo = JsonSerializer.Deserialize<List<MaterialCatalogoDto>>(
                datosJson,
                JsonOptionsCaseInsensitive);

            if (materialesCatalogo != null && materialesCatalogo.Count > 0)
            {
                return materialesCatalogo;
            }

            var respuestaWrapper = JsonSerializer.Deserialize<MaterialCatalogoRespuestaDto>(
                datosJson,
                JsonOptionsCaseInsensitive);
            return respuestaWrapper?.Data;
        }
        catch (JsonException ex)
        {
            var datosJsonPreview = datosJson.Length > 500
                ? datosJson.Substring(0, 500)
                : datosJson;
            
            loggerEventGrid.Warning(
                "Error al deserializar respuesta de materiales desde gRPC",
                new Dictionary<string, string>
                {
                    { "DatosJson", datosJsonPreview },
                    { "Error", ex.Message }
                });
            return null;
        }
    }

    /// <summary>
    /// Registra información de una parte del DetalleEstructura
    /// </summary>
    private static void LogParteDetalleEstructura(DetalleEstructuraItemDto parte, ILoggerPort loggerEventGrid)
    {
        loggerEventGrid.Info(
            "Procesando parte del DetalleEstructura",
            new Dictionary<string, string>
            {
                { "Parte", parte.Parte },
                { "Hormigon", parte.Hormigon.ToString() },
                { "Metalica", parte.Metalica.ToString() },
                { "Madera", parte.Madera.ToString() },
                { "LadrilloBloque", parte.LadrilloBloque.ToString() },
                { "Eternit", parte.Eternit.ToString() }
            });
    }

    /// <summary>
    /// Mapea los materiales de una parte específica del DetalleEstructura
    /// </summary>
    private static List<int> MapearMaterialesDeParte(
        DetalleEstructuraItemDto parte,
        List<MaterialCatalogoDto> materialesCatalogo,
        ILoggerPort loggerEventGrid)
    {
        var materialesIds = new List<int>();

        if (parte.Hormigon)
        {
            AgregarMaterialSiExiste(materialesIds, materialesCatalogo, NombreMaterialHormigon, NombreMaterialHormigon, loggerEventGrid);
        }

        if (parte.Metalica)
        {
            AgregarMaterialSiExiste(materialesIds, materialesCatalogo, NombreMaterialMetalica, NombreMaterialMetalica, loggerEventGrid);
        }

        if (parte.Madera)
        {
            AgregarMaterialSiExiste(materialesIds, materialesCatalogo, NombreMaterialMadera, NombreMaterialMadera, loggerEventGrid);
        }

        if (parte.LadrilloBloque)
        {
            var material = BuscarMaterialPorNombre(materialesCatalogo, NombreMaterialLadrilloBloque) ??
                          BuscarMaterialPorNombre(materialesCatalogo, NombreMaterialLadrillo) ??
                          BuscarMaterialPorNombre(materialesCatalogo, NombreMaterialBloque);
            if (material != null)
            {
                materialesIds.Add(material.Id);
                loggerEventGrid.Info($"Material {MensajeLogMaterialLadrilloBloque} encontrado", new Dictionary<string, string> { { "Id", material.Id.ToString() }, { "Nombre", material.Name } });
            }
            else
            {
                loggerEventGrid.Warning($"Material {MensajeLogMaterialLadrilloBloque} no encontrado en catálogo", new Dictionary<string, string>());
            }
        }

        if (parte.Eternit)
        {
            AgregarMaterialSiExiste(materialesIds, materialesCatalogo, NombreMaterialEternit, NombreMaterialEternit, loggerEventGrid);
        }

        return materialesIds;
    }

    /// <summary>
    /// Agrega el ID del material al conjunto si existe en el catálogo
    /// </summary>
    private static void AgregarMaterialSiExiste(
        List<int> materialesIds,
        List<MaterialCatalogoDto> materialesCatalogo,
        string nombreMaterial,
        string nombreLog,
        ILoggerPort loggerEventGrid)
    {
        var material = BuscarMaterialPorNombre(materialesCatalogo, nombreMaterial);
        if (material != null)
        {
            materialesIds.Add(material.Id);
            loggerEventGrid.Info($"Material {nombreLog} encontrado", new Dictionary<string, string> { { "Id", material.Id.ToString() } });
        }
        else
        {
            loggerEventGrid.Warning($"Material {nombreLog} no encontrado en catálogo", new Dictionary<string, string>());
        }
    }

    /// <summary>
    /// Busca un material en el catálogo por nombre (comparación case-insensitive)
    /// </summary>
    public static MaterialCatalogoDto? BuscarMaterialPorNombre(
        List<MaterialCatalogoDto> materiales,
        string nombreBuscado)
    {
        if (materiales == null || materiales.Count == 0 || string.IsNullOrWhiteSpace(nombreBuscado))
        {
            return null;
        }

        return materiales.FirstOrDefault(m =>
            string.Equals(m.Name, nombreBuscado, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(m.Code) && 
             string.Equals(m.Code, nombreBuscado, StringComparison.OrdinalIgnoreCase)));
    }
}
