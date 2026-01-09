namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// DTO de cliente para respuestas
/// </summary>
public record ClienteDto(
    Guid IdClientes,
    Guid IdPersonas,
    Guid IdCatGenero,
    Guid IdCatEstadoCivil,
    Guid IdCatNacionalidad,
    Guid IdCatProvinciaNacimiento,
    DateTime FechaNacimiento,
    Guid IdCatProvinciaResidencia,
    Guid IdCatCiudadResidencia,
    Guid IdCatOcupacion,
    string? NombreEmpresaTrabajo,
    Guid? IdCatProvinciaTrabajo,
    Guid? IdCatCiudadTrabajo,
    string? TelefonoTrabajo,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
