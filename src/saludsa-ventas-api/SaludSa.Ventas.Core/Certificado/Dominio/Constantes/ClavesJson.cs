namespace SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

/// <summary>
/// Constantes para claves JSON repetidas (S1192)
/// </summary>
public static class ClavesJson
{
    public const string NumeroCertificado = "numeroCertificado";
    public const string NumeroCertificadoSnakeCase = "numero_certificado";
    public const string NumeroCertificadoIngles = "certificate_number";
    public const string VentaId = "ventaId";
    public const string ContratoId = "contratoId";
    public const string ContratoIdSnakeCase = "contrato_id";
    public const string ContratoIdPascalCase = "ContratoId";
    
    // Constantes para extracción de arrays de planes/productos desde JSON
    public const string Data = "data";
    public const string Datos = "datos";
    public const string Productos = "productos";
    public const string Planes = "planes";
    public const string PlanesAgrupados = "planesAgrupados";
    
    // Constantes para búsqueda de tipo de plan
    public const string Metadata = "metadata";
    public const string TipoProducto = "tipoProducto";
    public const string PlanProductTypeName = "plan_product_type_name";
    public const string TipoCliente = "tipoCliente";
    public const string NombrePlanJson = "nombrePlan";
    
    // Constantes para búsqueda de código de identificación
    public const string Code = "code";
    public const string Name = "name";
}
