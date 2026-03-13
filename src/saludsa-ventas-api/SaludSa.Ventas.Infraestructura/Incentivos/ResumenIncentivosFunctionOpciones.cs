namespace SaludSa.Ventas.Infraestructura.Incentivos;

/// <summary>
/// Opciones de configuración para el cliente de la Function de resumen de incentivos.
/// La URL base debe configurarse en BaseUrl o vía Key Vault (clave KeyVault:ResumenIncentivosFunctionBaseUrlSecret);
/// si no está configurada, se lanza <see cref="InvalidOperationException"/>.
/// </summary>
public class ResumenIncentivosFunctionOpciones
{
    /// <summary>Sección de configuración</summary>
    public const string Seccion = "Incentivos:ResumenFunction";

    /// <summary>Clave de configuración con la URL base (config normal, sin Key Vault). Tiene prioridad sobre Key Vault.</summary>
    public const string FunctionsBaseUrlConfigKey = "Functions:ResumenIncentivosFunctionBaseUrl";

    /// <summary>Clave de configuración con el nombre del secreto en Key Vault que contiene la URL base (solo si no está Functions:ResumenIncentivosFunctionBaseUrl).</summary>
    public const string KeyVaultBaseUrlSecretConfigKey = "KeyVault:ResumenIncentivosFunctionBaseUrlSecret";

    /// <summary>URL base de la API/Function (opcional si se usa Key Vault)</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Timeout en segundos para la llamada HTTP</summary>
    public int TimeoutSeconds { get; set; } = 90;

    /// <summary>Ruta relativa del endpoint GraphQL (ej. api/graphql). Se usa cuando la API está parametrizada como tipo query/mutation.</summary>
    public string GraphqlRuta { get; set; } = "api/graphql";
}
