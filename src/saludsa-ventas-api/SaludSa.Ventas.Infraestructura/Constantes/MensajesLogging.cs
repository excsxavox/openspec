namespace SaludSa.Ventas.Infraestructura.Constantes;

/// <summary>
/// Constantes para mensajes de logging repetidos (S1192)
/// </summary>
public static class MensajesLogging
{
    public const string ServicioCatalogosNoDisponibleGrpc = "El servicio de catálogos no está disponible (gRPC Unavailable)";
    public const string ErrorDeserializarJsonCiudades = "Error al deserializar respuesta JSON del catálogo de ciudades";
    public const string ErrorDeserializarJsonTiposIdentificacion = "Error al deserializar respuesta JSON del catálogo de tipos de identificación";
    public const string ErrorConvertirCodigoProvincia = "Error al convertir código de provincia a ID de Affinity";
    public const string ErrorConvertirCodigoCiudad = "Error al convertir código de ciudad a ID de Affinity";
    public const string ErrorObtenerCodigoIdentificacion = "Error al obtener código de identificación desde catálogo de Affinity";
    public const string NoSePudoObtenerProvincias = "No se pudo obtener provincias desde el catálogo de Affinity";
    public const string NoSePudoObtenerCiudades = "No se pudo obtener ciudades desde el catálogo de Affinity";
    public const string SeEsperaGuidParaBuscarEnCatalogoDetalles = "Se espera un GUID para buscar en CatalogoDetalles.";
}
