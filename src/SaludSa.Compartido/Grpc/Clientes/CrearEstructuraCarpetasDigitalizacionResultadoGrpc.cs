namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Resultado de la llamada gRPC <c>CrearEstructuraCarpetasDigitalizacion</c> al servicio de Blob/Digitalización.
/// </summary>
/// <param name="Exito">Indica si la operación fue exitosa.</param>
/// <param name="Mensaje">Mensaje descriptivo.</param>
/// <param name="NombreCarpetaRaizSanitizado">Nombre de carpeta raíz aplicado en el servidor.</param>
/// <param name="RutasMarcadoresCreadas">Rutas de marcadores creados en la llamada.</param>
/// <param name="RutasMarcadoresExistentes">Rutas que ya existían.</param>
public record CrearEstructuraCarpetasDigitalizacionResultadoGrpc(
    bool Exito,
    string Mensaje,
    string NombreCarpetaRaizSanitizado,
    List<string> RutasMarcadoresCreadas,
    List<string> RutasMarcadoresExistentes);
