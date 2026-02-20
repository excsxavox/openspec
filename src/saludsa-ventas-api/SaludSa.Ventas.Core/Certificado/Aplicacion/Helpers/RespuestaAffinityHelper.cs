using System.Text.Json;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para extraer datos de respuestas de Affinity
/// </summary>
public static class RespuestaAffinityHelper
{
    /// <summary>
    /// Extrae el número de certificado y el contract_id de la respuesta JSON de Affinity
    /// Busca en "data" si existe, sino busca directamente en la raíz
    /// </summary>
    public static (string? numeroCertificado, long? contractId) ExtraerDatosRespuesta(JsonElement respuesta)
    {
        string? numeroCertificado = null;
        long? contractId = null;

        // Buscar dentro de "data" si existe, sino buscar directamente en la raíz
        JsonElement dataElement = respuesta;
        if (respuesta.TryGetProperty("data", out var dataProperty))
        {
            dataElement = dataProperty;
        }

        // Buscar certificate_number (snake_case) o numeroCertificado (camelCase)
        if (dataElement.TryGetProperty("certificate_number", out var certElement) ||
            dataElement.TryGetProperty("numeroCertificado", out certElement))
        {
            numeroCertificado = certElement.GetString();
        }

        // Buscar contract_id en el JSON (snake_case) - número
        if (dataElement.TryGetProperty("contract_id", out var contractIdElement) &&
            contractIdElement.ValueKind == JsonValueKind.Number)
        {
            contractId = contractIdElement.GetInt64();
        }

        return (numeroCertificado, contractId);
    }
}
