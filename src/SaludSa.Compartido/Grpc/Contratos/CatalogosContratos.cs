namespace SaludSa.Compartido.Grpc.Contratos;

/// <summary>
/// Respuesta de precarga de catalogos
/// </summary>
public record PrecargaCatalogosRespuesta(
    bool Exito,
    string Mensaje,
    int CatalogosActualizados,
    List<string> Catalogos,
    DateTime FechaPrecarga
);

/// <summary>
/// Respuesta de catalogo generico
/// </summary>
public record CatalogoRespuestaDto(
    bool Exito,
    string Mensaje,
    string DatosJson,
    int TotalRegistros
);

/// <summary>
/// Respuesta de catalogo tipado
/// </summary>
public record CatalogoRespuestaDto<T>(
    bool Exito,
    string Mensaje,
    T? Datos,
    int TotalRegistros
);







