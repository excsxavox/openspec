namespace SaludSa.Menu.Core.Aplicacion.DTOs;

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
    List<MenuItemDto> Children  // 🔄 RECURSIVO
);

