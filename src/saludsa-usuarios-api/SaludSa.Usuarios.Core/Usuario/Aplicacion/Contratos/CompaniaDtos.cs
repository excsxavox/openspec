namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO de respuesta para una compañía en el listado
/// </summary>
public record CompaniaItemDto(
    Guid IdCompania,
    string CodigoCompania,
    string RazonSocial
);

