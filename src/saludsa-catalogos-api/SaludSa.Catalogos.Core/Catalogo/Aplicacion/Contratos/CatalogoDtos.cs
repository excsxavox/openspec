namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Datos de precarga de catálogos (para usar dentro de RespuestaApi)
/// </summary>
public record PrecargarCatalogosDto(
    int CatalogosActualizados,
    List<string> Catalogos,
    DateTime FechaPrecarga
);


