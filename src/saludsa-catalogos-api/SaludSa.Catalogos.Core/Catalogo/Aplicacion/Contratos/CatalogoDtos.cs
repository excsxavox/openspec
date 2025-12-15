namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Respuesta de precarga de catálogos
/// </summary>
public record PrecargarCatalogosRespuesta(
    bool Exitoso,
    int CatalogosActualizados,
    List<string> CatalogosActualizadosLista,
    List<string> Errores,
    DateTime FechaPrecarga
);

/// <summary>
/// Respuesta de obtención de catálogo desde caché
/// </summary>
public record ObtenerCatalogoRespuesta<T>(
    bool Encontrado,
    T? Datos,
    DateTime? FechaCache
);


