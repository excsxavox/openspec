namespace SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

/// <summary>
/// Constantes para valores adicionales repetidos (S1192)
/// </summary>
public static class ValoresAdicionales
{
    public const string Cedula = "CED";
    public const string Cel = "CEL";
    public const string Tel = "TEL";
    public const string Null = "null";
    public const int VendedorIdAffinityFallback = 227;
    
    /// <summary>
    /// IdTipoCliente = 1 cuando el contratante y el titular son la misma persona
    /// </summary>
    public const int IdTipoClienteMismoContratanteTitular = 1;
    
    /// <summary>
    /// IdTipoCliente = 2 cuando el contratante y el titular son personas diferentes
    /// </summary>
    public const int IdTipoClienteContratanteTitularDiferentes = 2;
}
