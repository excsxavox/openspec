using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Constantes;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Construye claves Redis para fragmentos mensuales cacheables (misma solicitud lógica por tramo de calendario, sin paginación final).
/// </summary>
public static class IncentivosPuntosConsultaCacheClaveHelper
{
    private static readonly JsonSerializerOptions OpcionesHuellaJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Clave para la lista devuelta por el repositorio para un único mes calendario y operación (resumen o detalle listado).
    /// Excluye <c>Pagina</c>, <c>TamanoPagina</c> y flags aplicados tras unir meses.
    /// </summary>
    public static string ConstruirClaveListaPorMes(string sufijoOperacion, ConsultarIncentivosPuntosSolicitudDto solicitudMes)
    {
        ArgumentNullException.ThrowIfNull(solicitudMes);
        ArgumentException.ThrowIfNullOrWhiteSpace(sufijoOperacion);

        var huella = IncentivosPuntosListaMesHuella.CrearDesdeSolicitudMes(solicitudMes);
        var json = JsonSerializer.Serialize(huella, OpcionesHuellaJson);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

        return IncentivosPuntosCacheConstantes.PrefijoClaveRedisListaMes + ":" + sufijoOperacion + ":" + hash;
    }
}
