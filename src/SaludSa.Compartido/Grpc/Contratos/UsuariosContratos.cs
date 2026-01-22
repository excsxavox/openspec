namespace SaludSa.Compartido.Grpc.Contratos;

/// <summary>
/// Respuesta con datos de lugar desde gRPC
/// </summary>
public record LugarRespuestaDto(
    Guid IdLugar,
    Guid IdCompania,
    Guid IdZona,
    Guid? IdLugarPadre,
    string CodigoLugar,
    string NombreLugar,
    bool Activo,
    int? IdAffinity
);

/// <summary>
/// Respuesta con datos de zona desde gRPC
/// </summary>
public record ZonaRespuestaDto(
    Guid IdZona,
    Guid IdCompania,
    Guid? IdZonaPadre,
    string TipoZona,
    string NombreZona,
    string RutaZona,
    int Nivel,
    bool Activo
);
