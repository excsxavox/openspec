namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// DTO de cliente para respuestas
/// </summary>
public record ClienteDto(
    Guid IdClientes,
    Guid IdPersonas,
    string IdCatGenero,
    string IdCatEstadoCivil,
    string IdCatNacionalidad,
    string IdCatProvinciaNacimiento,
    DateTime FechaNacimiento,
    string IdCatProvinciaResidencia,
    string IdCatCiudadResidencia,
    string IdCatOcupacion,
    string? NombreEmpresaTrabajo,
    string? IdCatProvinciaTrabajo,
    string? IdCatCiudadTrabajo,
    string? TelefonoTrabajo,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
