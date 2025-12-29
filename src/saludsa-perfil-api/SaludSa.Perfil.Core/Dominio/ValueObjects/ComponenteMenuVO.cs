namespace SaludSa.Perfil.Core.Dominio.ValueObjects;

/// <summary>
/// Value Object que representa los datos de un componente de UI
/// obtenidos desde el microservicio de Menú
/// </summary>
public record ComponenteMenuVO(
    Guid Id,
    string Codigo,
    string Nombre,
    string? Icono,
    string? Ruta,
    int Orden,
    bool EsVisible,
    bool Activo,
    Guid? IdComponentePadre
);

