namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Constantes para formatos de fecha y hora utilizados en el sistema
/// </summary>
public static class Constantes
{
    /// <summary>
    /// Formato de fecha: dd/MM/yyyy
    /// Ejemplo: 01/12/2024
    /// </summary>
    public const string FORMATO_FECHA = "dd/MM/yyyy";

    /// <summary>
    /// Formato de fecha con hora: dd/MM/yyyy HH:mm:ss
    /// Ejemplo: 01/12/2024 14:30:45
    /// </summary>
    public const string FORMATO_FECHA_HORA = "dd/MM/yyyy HH:mm:ss";

    /// <summary>
    /// Formato de fecha ISO (solo día): yyyy-MM-dd.
    /// Ejemplo: 2024-03-18
    /// </summary>
    public const string FORMATO_FECHA_ISO = "yyyy-MM-dd";

    /// <summary>
    /// Constantes relacionadas con Affinity API
    /// </summary>
    public static class Affinity
    {
        /// <summary>
        /// Classification ID que identifica a los sponsors en Affinity
        /// </summary>
        public const int ClassificationIdSponsor = 4;

        /// <summary>
        /// Status activo para empresas/sponsors en Affinity
        /// </summary>
        public const string StatusActivo = "ACTIVO";

        /// <summary>
        /// Endpoint de autenticación en Affinity API
        /// </summary>
        public const string AuthenticateEndpoint = "/user/authenticate";
    }
}
