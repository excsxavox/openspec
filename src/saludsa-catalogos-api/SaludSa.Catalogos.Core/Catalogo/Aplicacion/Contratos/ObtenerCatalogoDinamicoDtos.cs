namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

public record ObtenerCatalogoDinamicoRequest(
    string TipoCatalogo,
    Dictionary<string, string> Parametros,
    int? ClassificationId = null);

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
    int? ClassificationId = null);

