using System.Text.Json;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para validación de sponsors y procesamiento de empresas desde caché
/// Elimina duplicación entre ObtenerGruposProductoCasoDeUso y ObtenerProductosCasoDeUso
/// </summary>
public static class ValidacionSponsorHelper
{
    /// <summary>
    /// Valida que el sponsor existe y está activo en el sistema
    /// </summary>
    public static async Task<(bool esValido, string mensaje, string? nombreSponsor)> ValidarSponsorAsync(
        long sponsorId,
        IServicioCache cache,
        ILoggerPort logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var empresasArray = await ObtenerEmpresasDesdeCacheAsync(cache, logger, cancellationToken);
            if (empresasArray == null)
            {
                return (false, "Sistema temporalmente no disponible. Intente nuevamente.", null);
            }

            var empresa = BuscarEmpresaPorId(empresasArray.Value, sponsorId);
            if (!empresa.HasValue)
            {
                return (false, $"El sponsor {sponsorId} no existe en el sistema", null);
            }

            var empresaValue = empresa!.Value;
            var errorValidacion = ValidarEstadoYClasificacionSponsor(empresaValue, sponsorId);
            if (errorValidacion != null)
            {
                return (false, errorValidacion, null);
            }

            var nombreSponsor = ObtenerNombreEmpresa(empresaValue);
            return (true, "Sponsor válido", nombreSponsor);
        }
        catch (Exception ex)
        {
            logger.Error(
                "Error al validar sponsor",
                ex,
                new Dictionary<string, string> { { "SponsorId", sponsorId.ToString() } });
            return (false, "Error al validar sponsor", null);
        }
    }

    /// <summary>
    /// Obtiene el array de empresas desde caché
    /// </summary>
    public static async Task<JsonElement?> ObtenerEmpresasDesdeCacheAsync(
        IServicioCache cache,
        ILoggerPort logger,
        CancellationToken cancellationToken)
    {
        var claveEmpresas = "affinity:catalogos:empresas";
        var jsonEmpresas = await cache.ObtenerRawAsync(claveEmpresas, cancellationToken);

        if (string.IsNullOrEmpty(jsonEmpresas))
        {
            logger.Warning("Catálogo de empresas no disponible en caché", new Dictionary<string, string>());
            return null;
        }

        return JsonSerializer.Deserialize<JsonElement>(jsonEmpresas);
    }

    /// <summary>
    /// Busca una empresa por su ID en el array de empresas
    /// </summary>
    public static JsonElement? BuscarEmpresaPorId(JsonElement empresasArray, long sponsorId)
    {
        foreach (var empresa in empresasArray.EnumerateArray())
        {
            if (!empresa.TryGetProperty("id", out var companyId))
                continue;

            var id = ObtenerValorLong(companyId);
            if (id.HasValue && id.Value == sponsorId)
                return empresa;
        }

        return null;
    }

    /// <summary>
    /// Obtiene el nombre de una empresa desde un JsonElement
    /// </summary>
    public static string? ObtenerNombreEmpresa(JsonElement empresa)
    {
        return empresa.TryGetProperty("name", out var nombre) 
            ? nombre.GetString() 
            : null;
    }

    /// <summary>
    /// Valida el estado y clasificación de un sponsor
    /// </summary>
    public static string? ValidarEstadoYClasificacionSponsor(JsonElement empresa, long sponsorId)
    {
        // Verificar que esté activo
        if (empresa.TryGetProperty("status", out var status))
        {
            var estadoStr = status.GetString();
            if (estadoStr != null && !estadoStr.Equals(Constantes.Affinity.StatusActivo, StringComparison.OrdinalIgnoreCase))
            {
                return $"El sponsor {sponsorId} no está activo";
            }
        }

        // Verificar que sea sponsor
        if (empresa.TryGetProperty("classification_id", out var classification))
        {
            var classId = ObtenerValorLong(classification);
            if (!classId.HasValue || classId.Value != Constantes.Affinity.ClassificationIdSponsor)
            {
                return $"La empresa {sponsorId} no es un sponsor válido";
            }
        }

        return null;
    }

    /// <summary>
    /// Obtiene un valor long de un JsonElement que puede ser int o double
    /// </summary>
    public static long? ObtenerValorLong(JsonElement elemento)
    {
        if (elemento.ValueKind == JsonValueKind.Number)
        {
            if (elemento.TryGetInt64(out var longValue))
            {
                return longValue;
            }

            if (elemento.TryGetDouble(out var doubleValue))
            {
                return (long)doubleValue;
            }
        }

        return null;
    }

    /// <summary>
    /// Verifica si un plan está disponible para formularios (activo)
    /// </summary>
    public static bool EsPlanActivo(JsonElement plan)
    {
        if (plan.TryGetProperty("is_available_for_form", out var isAvailable))
        {
            if (isAvailable.ValueKind == JsonValueKind.True)
                return true;
            if (isAvailable.ValueKind == JsonValueKind.False)
                return false;
                
            // Si es string
            var availableStr = isAvailable.GetString();
            return availableStr != null && availableStr.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        // Si no tiene el campo, asumir que no está disponible
        return false;
    }
}
