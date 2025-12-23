namespace SaludSa.Ventas.Core.Certificado.Dominio.Puertos;

/// <summary>
/// Puerto (interfaz) para obtener el catálogo de variables de certificados
/// </summary>
public interface ICatalogoCertificadosPort
{
    /// <summary>
    /// Obtiene el catálogo de variables para certificados
    /// </summary>
    Task<CatalogoCertificadosDto?> ObtenerCatalogoAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO para el catálogo de certificados
/// </summary>
public class CatalogoCertificadosDto
{
    public List<VariableCertificadoDto> Variables { get; set; } = new();
}

/// <summary>
/// DTO para una variable de certificado
/// </summary>
public class VariableCertificadoDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}


