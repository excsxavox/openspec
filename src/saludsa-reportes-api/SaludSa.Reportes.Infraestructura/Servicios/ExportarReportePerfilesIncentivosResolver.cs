using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Resuelve la colección <c>perfiles</c> para exportaciones de incentivos: misma semántica que el body HTTP de Ventas
/// (raíz del DTO) y compatibilidad con clientes que envían <c>perfiles</c> dentro de <see cref="ExportarReporteRequest.Filtros"/>.
/// </summary>
public static class ExportarReportePerfilesIncentivosResolver
{
    private const string PropiedadPerfiles = "perfiles";

    private static readonly JsonSerializerOptions OpcionesDeserializacionPerfiles = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Si la raíz trae <c>perfiles</c> no vacío, los devuelve; si no, intenta leer <c>filtros.perfiles</c> como arreglo de
    /// <see cref="PerfilIncentivoExportacionEntrada"/> (GUID y código de rol).
    /// </summary>
    /// <param name="request">Request de exportación estándar de reportes.</param>
    /// <returns>Lista efectiva o <see langword="null"/> si no hay ninguna fuente válida.</returns>
    public static IReadOnlyList<PerfilIncentivoExportacionEntrada>? ObtenerPerfilesEfectivos(
        ExportarReporteRequest request) =>
        ObtenerPerfilesEfectivos(request.Perfiles, request.Filtros);

    /// <summary>
    /// Igual que <see cref="ObtenerPerfilesEfectivos(ExportarReporteRequest)"/> pero con argumentos explícitos (pruebas).
    /// </summary>
    public static IReadOnlyList<PerfilIncentivoExportacionEntrada>? ObtenerPerfilesEfectivos(
        IReadOnlyList<PerfilIncentivoExportacionEntrada>? perfilesRaiz,
        JsonElement filtros)
    {
        if (perfilesRaiz is { Count: > 0 })
            return perfilesRaiz;

        return DeserializarPerfilesDesdeFiltros(filtros);
    }

    private static List<PerfilIncentivoExportacionEntrada>? DeserializarPerfilesDesdeFiltros(JsonElement filtros)
    {
        if (filtros.ValueKind != JsonValueKind.Object)
            return null;

        if (!TryGetPropertyInsensitive(filtros, PropiedadPerfiles, out var arreglo))
            return null;

        if (arreglo.ValueKind != JsonValueKind.Array || arreglo.GetArrayLength() == 0)
            return null;

        try
        {
            return JsonSerializer.Deserialize<List<PerfilIncentivoExportacionEntrada>>(
                arreglo.GetRawText(),
                OpcionesDeserializacionPerfiles);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetPropertyInsensitive(JsonElement elemento, string nombre, out JsonElement valor)
    {
        valor = default;
        if (elemento.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var prop in elemento.EnumerateObject())
        {
            if (!string.Equals(prop.Name, nombre, StringComparison.OrdinalIgnoreCase))
                continue;
            valor = prop.Value;
            return true;
        }

        return false;
    }
}
