namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Respuesta de la creación de la estructura de carpetas virtuales en Blob Storage.
/// </summary>
/// <param name="NombreCarpetaRaizSanitizado">Nombre de carpeta raíz aplicado tras sanitizar.</param>
/// <param name="RutasMarcadoresCreadas">Rutas de marcadores creados en esta llamada.</param>
/// <param name="RutasMarcadoresExistentes">Rutas que ya existían.</param>
public record CrearEstructuraCarpetasBlobDigitalizacionResponse(
    string NombreCarpetaRaizSanitizado,
    List<string> RutasMarcadoresCreadas,
    List<string> RutasMarcadoresExistentes);
