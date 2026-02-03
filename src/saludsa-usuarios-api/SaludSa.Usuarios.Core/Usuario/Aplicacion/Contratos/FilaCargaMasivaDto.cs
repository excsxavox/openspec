namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO que representa una fila del Excel de carga masiva
/// </summary>
public record FilaCargaMasivaDto(
    int NumeroFila,
    string? Nombres,
    string? Apellidos,
    string? TipoIdentificacion,
    string? Identificacion,
    string? Email,
    string? CodUsuario,
    Guid? IdPerfil,
    Guid? IdJerarquia, // GUID para jerarquía
    List<Guid> IdsLugares // Lista dinámica de IDs de lugares (GUIDs) para zonificación (del Excel, puede tener cualquier cantidad)
);

/// <summary>
/// Resultado de validación de una fila
/// </summary>
public record ResultadoValidacionFila(
    int NumeroFila,
    bool EsValida,
    List<string> Errores
);