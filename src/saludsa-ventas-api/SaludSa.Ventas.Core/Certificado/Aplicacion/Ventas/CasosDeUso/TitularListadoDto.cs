namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// DTO mínimo de un titular asociado a un contratante en el listado de clientes.
/// </summary>
public record TitularListadoDto(
    /// <summary>Identificador único del cliente titular.</summary>
    string Id,
    /// <summary>Nombre completo del titular.</summary>
    string Nombre);
