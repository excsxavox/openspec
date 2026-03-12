using System.Text.Json;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.ConexionExterna.Core.Aplicacion;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene gestiones de campaña de bienvenida desde CustomerSupport API (endpoint /api/CustomerSupport/welcomeCampaign)
/// </summary>
public class ObtenerWelcomeCampaignCustomerSupportCasoDeUso : IObtenerWelcomeCampaignCustomerSupportCasoDeUso
{
    /// <summary>Ruta del endpoint de campaña de bienvenida (se concatena a la BaseUrl de CustomerSupport).</summary>
    private const string RUTA_WELCOME_CAMPAIGN = "CustomerSupport/welcomeCampaign";

    private readonly IClienteHttpExterno _clienteHttpExterno;
    private readonly IOptions<CustomerSupportClienteOptions> _opcionesCustomerSupport;
    private readonly IAffinityClientePort _affinityCliente;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Inicializa el caso de uso con las dependencias necesarias
    /// </summary>
    public ObtenerWelcomeCampaignCustomerSupportCasoDeUso(
        IClienteHttpExterno clienteHttpExterno,
        IOptions<CustomerSupportClienteOptions> opcionesCustomerSupport,
        IAffinityClientePort affinityCliente)
    {
        _clienteHttpExterno = clienteHttpExterno ?? throw new ArgumentNullException(nameof(clienteHttpExterno));
        _opcionesCustomerSupport = opcionesCustomerSupport ?? throw new ArgumentNullException(nameof(opcionesCustomerSupport));
        _affinityCliente = affinityCliente ?? throw new ArgumentNullException(nameof(affinityCliente));
    }

    /// <summary>
    /// Ejecuta la obtención de gestiones de campaña de bienvenida desde CustomerSupport API
    /// </summary>
    /// <param name="clientId">ID del cliente para filtrar las gestiones</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de campaña de bienvenida o lista vacía si hay error</returns>
    public async Task<List<WelcomeCampaignCustomerSupportDto>> EjecutarAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return new List<WelcomeCampaignCustomerSupportDto>();
        }

        var baseUrl = _opcionesCustomerSupport.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CustomerSupportClienteOptions.BaseUrl no está configurado. " +
                "Debe venir de Key Vault: CustomerSupport--BaseUrl");
        }

        try
        {
            var token = await _affinityCliente.AutenticarAsync(cancellationToken);

            var baseNormalizada = baseUrl.TrimEnd();
            if (!baseNormalizada.EndsWith('/'))
            {
                baseNormalizada += '/';
            }

            var urlCompleta = $"{baseNormalizada}{RUTA_WELCOME_CAMPAIGN}?client_id={Uri.EscapeDataString(clientId)}";

            var encabezados = new Dictionary<string, string>
            {
                { "Authorization", $"Bearer {token}" }
            };

            var request = new LlamadaExternaRequest
            {
                Url = urlCompleta,
                Metodo = "GET",
                Encabezados = encabezados,
                TimeoutSegundos = 30
            };

            var respuesta = await _clienteHttpExterno.EjecutarAsync(request, cancellationToken);

            if (respuesta.CodigoEstado == 404)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var contenidoString = System.Text.Encoding.UTF8.GetString(respuesta.Contenido);

            if (respuesta.CodigoEstado < 200 || respuesta.CodigoEstado >= 300)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var respuestaWrapper = JsonSerializer.Deserialize<WelcomeCampaignCustomerSupportRespuesta>(
                contenidoString,
                JsonOptions);

            if (respuestaWrapper == null)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            if (!respuestaWrapper.Status)
            {
                return new List<WelcomeCampaignCustomerSupportDto>();
            }

            var lista = respuestaWrapper.Data ?? respuestaWrapper.Registros ?? new List<WelcomeCampaignCustomerSupportDto>();
            var preview = contenidoString.Length > 300 ? contenidoString[..300] + "..." : contenidoString;
            var primerType = lista.Count > 0 ? (lista[0].Type ?? "(null)") : "N/A";
            Console.WriteLine($"[WelcomeCampaign] Antes de rellenar: lista.Count={lista.Count}, primer Type='{primerType}', contenidoJson (primeros 300 chars)={preview}");
            return RellenarTypeYEmailDesdeJsonSiFaltan(contenidoString, lista);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Error al deserializar respuesta de welcomeCampaign desde CustomerSupport.",
                ex);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Error inesperado al consultar welcomeCampaign desde CustomerSupport.",
                ex);
        }
    }

    /// <summary>
    /// Si algún registro tiene Type o Email vacíos, intenta rellenarlos leyendo del JSON crudo de la API
    /// (por si la deserialización no mapea correctamente "type" / "email").
    /// </summary>
    private static List<WelcomeCampaignCustomerSupportDto> RellenarTypeYEmailDesdeJsonSiFaltan(
        string contenidoJson,
        List<WelcomeCampaignCustomerSupportDto> lista)
    {
        if (lista.Count == 0)
        {
            return lista;
        }

        try
        {
            using var doc = JsonDocument.Parse(contenidoJson);
            var root = doc.RootElement;
            Console.WriteLine($"[WelcomeCampaign] Root.ValueKind={root.ValueKind}");

            if (!TryGetDataArray(root, out var arr))
            {
                Console.WriteLine("[WelcomeCampaign] TryGetDataArray=false, no se encontró array en data/registros/raíz. Devolviendo lista sin rellenar.");
                return lista;
            }

            var arrLen = arr.GetArrayLength();
            Console.WriteLine($"[WelcomeCampaign] Array encontrado, longitud={arrLen}, lista.Count={lista.Count}");

            if (arrLen != lista.Count)
            {
                Console.WriteLine($"[WelcomeCampaign] Longitud distinta (arr={arrLen}, lista={lista.Count}). Devolviendo lista sin rellenar.");
                return lista;
            }

            var resultado = new List<WelcomeCampaignCustomerSupportDto>(lista.Count);
            for (var i = 0; i < lista.Count; i++)
            {
                var dto = lista[i];
                var needType = string.IsNullOrWhiteSpace(dto.Type);
                var needEmail = dto.Email == null || (dto.Email != null && string.IsNullOrWhiteSpace(dto.Email));
                if (!needType && !needEmail)
                {
                    resultado.Add(dto);
                    continue;
                }

                var el = arr[i];
                var rawType = GetStringFromElementIgnoreCase(el, "type");
                var rawEmail = GetStringFromElementIgnoreCase(el, "email");
                Console.WriteLine($"[WelcomeCampaign] Índice {i}: rawType='{rawType ?? "(null)"}', rawEmail='{rawEmail ?? "(null)"}', needType={needType}, needEmail={needEmail}");

                resultado.Add(dto with
                {
                    Type = needType ? (rawType ?? dto.Type) : dto.Type,
                    Email = needEmail ? (rawEmail ?? dto.Email) : dto.Email
                });
            }

            Console.WriteLine($"[WelcomeCampaign] Después de rellenar: primer Type='{resultado[0].Type ?? "(null)"}'");
            return resultado;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WelcomeCampaign] Excepción en RellenarTypeYEmailDesdeJsonSiFaltan: {ex.Message}");
            return lista;
        }
    }

    /// <summary>Obtiene el array de ítems desde la raíz (array directo), "data" o "registros", soportando un nivel de anidación.</summary>
    private static bool TryGetDataArray(JsonElement root, out JsonElement arr)
    {
        arr = default;
        if (root.ValueKind == JsonValueKind.Array)
        {
            arr = root;
            return true;
        }

        if (root.TryGetProperty("data", out var dataProp))
        {
            if (dataProp.ValueKind == JsonValueKind.Array)
            {
                arr = dataProp;
                return true;
            }
            if (dataProp.ValueKind == JsonValueKind.Object && dataProp.TryGetProperty("data", out var inner) && inner.ValueKind == JsonValueKind.Array)
            {
                arr = inner;
                return true;
            }
            if (dataProp.ValueKind == JsonValueKind.Object && dataProp.TryGetProperty("registros", out var regs) && regs.ValueKind == JsonValueKind.Array)
            {
                arr = regs;
                return true;
            }
        }

        if (root.TryGetProperty("registros", out var registros) && registros.ValueKind == JsonValueKind.Array)
        {
            arr = registros;
            return true;
        }

        return false;
    }

    /// <summary>Lee una propiedad string de un JsonElement por nombre ignorando mayúsculas/minúsculas.</summary>
    private static string? GetStringFromElementIgnoreCase(JsonElement el, string propertyName)
    {
        foreach (var prop in el.EnumerateObject())
        {
            if (!prop.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (prop.Value.ValueKind == JsonValueKind.Null || prop.Value.ValueKind == JsonValueKind.Undefined)
            {
                return null;
            }

            var s = prop.Value.GetString();
            return string.IsNullOrWhiteSpace(s) ? null : s;
        }

        return null;
    }
}
