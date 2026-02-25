namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// DTO simplificado de cliente para búsqueda por contratante/titular.
/// Contiene solo los campos requeridos: identificador, nombre completo e identificación.
/// </summary>
public record ClienteSimpleDto(
    /// <summary>
    /// Identificador único del cliente
    /// </summary>
    Guid IdClientes,

    /// <summary>
    /// Nombre completo (Nombres + Apellidos) o RazonSocial para empresas
    /// </summary>
    string NombreCompleto,

    /// <summary>
    /// Número de identificación del interviniente asociado
    /// </summary>
    string? NumeroIdentificacion);
