namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// DTO para representar un item del detalle de estructura de un inmueble
/// </summary>
public record DetalleEstructuraItemDto(
    string Parte,
    bool Hormigon,
    bool Metalica,
    bool Madera,
    bool LadrilloBloque,
    bool Eternit);
