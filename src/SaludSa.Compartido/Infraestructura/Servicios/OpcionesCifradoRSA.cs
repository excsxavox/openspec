namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Opciones de configuración para el servicio de cifrado RSA
/// </summary>
public class OpcionesCifradoRSA
{
    /// <summary>
    /// Tamaño de la clave RSA en bits (por defecto: 2048)
    /// </summary>
    public int TamanoClave { get; set; } = 2048;

    /// <summary>
    /// Formato de las claves (por defecto: PEM)
    /// </summary>
    public string Formato { get; set; } = "PEM";

    /// <summary>
    /// Tiempo de caché de las claves en segundos (por defecto: 3600 = 1 hora)
    /// </summary>
    public int TiempoCacheClavesSegundos { get; set; } = 3600;

    /// <summary>
    /// Número de reintentos al obtener claves desde Key Vault (por defecto: 3)
    /// </summary>
    public int ReintentosObtenerClave { get; set; } = 3;
}
