namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Solicitud para obtener un catálogo vía gRPC
/// </summary>
public record ObtenerCatalogoPorClaveGrpcRequest(string TipoCatalogo, long Id);

/// <summary>
/// Resultado para la obtención de catálogos vía gRPC
/// </summary>
public record ObtenerCatalogoPorClaveGrpcResultado(
    bool Exitoso,
    string? Mensaje,
    string? DatosJson,
    int TotalRegistros,
    string? Error = null);

