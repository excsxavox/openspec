namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO con información del titular de la venta
/// </summary>
public record TitularDto(
    Guid IdClientes,
    Guid IdIntervinientes,
    string? NumeroIdentificacion,
    string? TipoIdentificacion,
    string? Nombres,
    string? Apellidos,
    string? NombreCompleto,
    string? CorreoElectronico,
    string? Telefono,
    string? Celular);
