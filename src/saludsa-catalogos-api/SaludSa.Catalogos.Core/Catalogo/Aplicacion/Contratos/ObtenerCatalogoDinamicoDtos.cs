namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

public record ObtenerCatalogoDinamicoRequest(
    string TipoCatalogo,
    Dictionary<string, string> Parametros,
    int? ClassificationId = null,
    /// <summary>Cuando true (por defecto), solo se devuelven ítems activos. Cuando false, se devuelven todos. Null = no enviado por el front (se trata como true).</summary>
    bool? SoloActivos = null);

public record ObtenerCatalogoDinamicoResultado(
    bool Exitoso,
    object? Datos = null,
    string? Mensaje = null,
    string? CodigoError = null,
    int CodigoHttp = 200,
    List<string>? Errores = null);

/// <summary>
/// Request para obtener empresas filtradas por classification_id
/// </summary>
public record ObtenerEmpresasRequest(
    int? ClassificationId = null,
    /// <summary>Cuando true (por defecto), solo se devuelven empresas activas. Cuando false, se devuelven todas. Null = no enviado por el front (se trata como true).</summary>
    bool? SoloActivos = null);

