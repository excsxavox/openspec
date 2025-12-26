namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

public record ObtenerCatalogoDinamicoRequest(
    string TipoCatalogo,
    Dictionary<string, string> Parametros);

public record ObtenerCatalogoDinamicoResultado(
    bool Exitoso,
    object? Datos = null,
    string? Mensaje = null,
    string? CodigoError = null,
    int CodigoHttp = 200,
    List<string>? Errores = null);

