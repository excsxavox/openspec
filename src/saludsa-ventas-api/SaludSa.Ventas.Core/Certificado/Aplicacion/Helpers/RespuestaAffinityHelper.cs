using System.Text.Json;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para extraer datos de respuestas de Affinity
/// </summary>
public static class RespuestaAffinityHelper
{
    /// <summary>
    /// Extrae el número de certificado, contract_id y contract_status_id de la respuesta JSON de Affinity.
    /// Busca en "data" si existe, sino busca directamente en la raíz.
    /// contract_status_id se persiste en Ventas como IdEstadoAffinity.
    /// </summary>
    public static (string? numeroCertificado, long? contractId, int? contractStatusId) ExtraerDatosRespuesta(JsonElement respuesta)
    {
        string? numeroCertificado = null;
        long? contractId = null;
        int? contractStatusId = null;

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

        // Buscar contract_status_id en el JSON (snake_case) - número; se guarda en Ventas como EstadoAffinity
        if (dataElement.TryGetProperty("contract_status_id", out var contractStatusIdElement) &&
            contractStatusIdElement.ValueKind == JsonValueKind.Number)
        {
            contractStatusId = contractStatusIdElement.GetInt32();
        }

        // Log consola: datos extraídos de la respuesta Affinity (para depurar EstadoAffinity)
        Console.WriteLine($"[Affinity] ExtraerDatosRespuesta: certificate_number={numeroCertificado}, contract_id={contractId}, contract_status_id={contractStatusId} (se guarda en EstadoAffinity)");

        return (numeroCertificado, contractId, contractStatusId);
    }
}
