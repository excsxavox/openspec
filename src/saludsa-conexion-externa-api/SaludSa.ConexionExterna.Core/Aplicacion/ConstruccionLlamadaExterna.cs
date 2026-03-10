using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion;

/// <summary>
/// Utilidad para construir <see cref="LlamadaExternaRequest"/> a partir de URL base,
/// ruta y token Bearer, evitando duplicación entre casos de uso.
/// </summary>
public static class ConstruccionLlamadaExterna
{
    private const int TimeoutSegundosPorDefecto = 30;

    /// <summary>
    /// Normaliza una URL base: recorta espacios al final y asegura que termine en '/'.
    /// </summary>
    /// <param name="baseUrl">URL base (ej: de configuración o Key Vault).</param>
    /// <returns>URL base normalizada, siempre terminando en '/'.</returns>
    public static string NormalizarBaseUrl(string baseUrl)
    {
        var normalizada = baseUrl.TrimEnd();
        if (normalizada.Length > 0 && !normalizada.EndsWith('/'))
        {
            normalizada += '/';
        }

        return normalizada;
    }

    /// <summary>
    /// Crea una solicitud GET para llamada externa con autorización Bearer.
    /// </summary>
    /// <param name="baseUrlNormalizada">URL base ya normalizada (usar <see cref="NormalizarBaseUrl"/>).</param>
    /// <param name="rutaYQuery">Ruta y opcionalmente query (ej: "dependents/123" o "digitalization/getFileName?contract_id=456"). BaseUrl debe incluir /api.</param>
    /// <param name="tokenBearer">Token Bearer para el encabezado Authorization.</param>
    /// <param name="encabezadosAdicionales">Encabezados opcionales (ej: accept: text/plain).</param>
    /// <param name="timeoutSegundos">Timeout en segundos. Por defecto 30.</param>
    /// <returns>Solicitud lista para enviar con <see cref="IClienteHttpExterno"/>.</returns>
    public static LlamadaExternaRequest CrearRequestGetConBearer(
        string baseUrlNormalizada,
        string rutaYQuery,
        string tokenBearer,
        IReadOnlyDictionary<string, string>? encabezadosAdicionales = null,
        int timeoutSegundos = TimeoutSegundosPorDefecto)
    {
        var urlCompleta = baseUrlNormalizada + rutaYQuery.TrimStart('/');
        var encabezados = new Dictionary<string, string>
        {
            { "Authorization", $"Bearer {tokenBearer}" }
        };

        if (encabezadosAdicionales != null)
        {
            foreach (var kv in encabezadosAdicionales)
            {
                encabezados[kv.Key] = kv.Value;
            }
        }

        return new LlamadaExternaRequest
        {
            Url = urlCompleta,
            Metodo = "GET",
            Encabezados = encabezados,
            TimeoutSegundos = timeoutSegundos
        };
    }

    /// <summary>
    /// Crea una solicitud GET sin autorización (solo encabezados opcionales, ej: accept: text/plain).
    /// </summary>
    /// <param name="baseUrlNormalizada">URL base ya normalizada (usar <see cref="NormalizarBaseUrl"/>).</param>
    /// <param name="rutaYQuery">Ruta y query (ej: "CustomerSupport/getAssistanceServicesByClientCompany?clientIdentification=4&amp;assistanceCompanyId=4"). BaseUrl debe incluir /api.</param>
    /// <param name="encabezados">Encabezados opcionales (ej: accept: text/plain).</param>
    /// <param name="timeoutSegundos">Timeout en segundos. Por defecto 30.</param>
    /// <returns>Solicitud lista para enviar con <see cref="IClienteHttpExterno"/>.</returns>
    public static LlamadaExternaRequest CrearRequestGetSinBearer(
        string baseUrlNormalizada,
        string rutaYQuery,
        IReadOnlyDictionary<string, string>? encabezados = null,
        int timeoutSegundos = TimeoutSegundosPorDefecto)
    {
        var urlCompleta = baseUrlNormalizada + rutaYQuery.TrimStart('/');
        var encabezadosDict = encabezados != null
            ? new Dictionary<string, string>(encabezados)
            : new Dictionary<string, string>();

        return new LlamadaExternaRequest
        {
            Url = urlCompleta,
            Metodo = "GET",
            Encabezados = encabezadosDict,
            TimeoutSegundos = timeoutSegundos
        };
    }
}
