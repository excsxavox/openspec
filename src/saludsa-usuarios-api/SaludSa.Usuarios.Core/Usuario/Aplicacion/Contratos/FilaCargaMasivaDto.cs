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
    string? CodPerfil,
    string? Jerarquia,
    string? CodZonificacionNivel1,
    string? CodZonificacionNivel2,
    string? CodZonificacionNivel3,
    string? CodZonificacionNivel4
);

/// <summary>
/// Resultado de validación de una fila
/// </summary>
public record ResultadoValidacionFila(
    int NumeroFila,
    bool EsValida,
    List<string> Errores
);