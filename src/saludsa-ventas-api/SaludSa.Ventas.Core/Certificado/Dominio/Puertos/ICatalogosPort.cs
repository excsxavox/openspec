namespace SaludSa.Ventas.Core.Certificado.Dominio.Puertos;

/// <summary>
/// Puerto (interfaz) para obtener catálogos del microservicio de Catalogos
/// </summary>
public interface ICatalogosPort
{
    /// <summary>
    /// Obtiene un catálogo completo (maestro + detalles) por su código
    /// </summary>
    Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Representa un catálogo completo con su maestro y detalles
/// </summary>
public record CatalogoCompleto
{
    public string Codigo { get; init; } = string.Empty;
    public List<CatalogoVariable> Variables { get; init; } = new();
}

/// <summary>
/// Representa una variable del catálogo (detalle)
/// </summary>
public record CatalogoVariable
{
    /// <summary>
    /// Código de la variable (ej: @prmNombres, @prmPlan)
    /// </summary>
    public string CodigoVariable { get; init; } = string.Empty;
    
    /// <summary>
    /// Descripción o valor de referencia
    /// </summary>
    public string Descripcion { get; init; } = string.Empty;
    
    /// <summary>
    /// Orden de la variable
    /// </summary>
    public int Orden { get; init; }
    
    /// <summary>
    /// Indica si está activa
    /// </summary>
    public bool EstaActiva { get; init; }
}

