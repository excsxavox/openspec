namespace SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

/// <summary>
/// Resultado de la creación de la estructura virtual de carpetas en el blob.
/// </summary>
/// <param name="RutasMarcadoresCreadas">Rutas de blob (relativas al contenedor) de marcadores creados en esta ejecución.</param>
/// <param name="RutasMarcadoresExistentes">Rutas que ya existían y no se volvieron a crear.</param>
public record CrearEstructuraVirtualBlobDigitalizacionSalida(
    List<string> RutasMarcadoresCreadas,
    List<string> RutasMarcadoresExistentes);
