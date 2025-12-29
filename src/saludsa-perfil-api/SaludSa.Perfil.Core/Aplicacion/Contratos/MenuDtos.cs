namespace SaludSa.Perfil.Core.Aplicacion.Contratos;

/// <summary>
/// Respuesta que contiene el menú completo del usuario
/// </summary>
public record MenuUsuarioRespuesta(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    List<MenuItemDto> Menu
);

/// <summary>
/// Representa un item de menú de forma recursiva
/// Puede ser un menú, submenú, botón, campo, o cualquier componente de UI
/// </summary>
public record MenuItemDto(
    Guid Id,
    string Codigo,
    string Label,
    string? Icon,
    string? Route,
    int Orden,
    bool EsVisible,
    string? AccionesPermitidas,
    List<MenuItemDto> Children  // 🔄 RECURSIVO
);

