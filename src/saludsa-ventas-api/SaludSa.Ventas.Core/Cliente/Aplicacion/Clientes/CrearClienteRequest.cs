namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para crear un nuevo cliente
/// </summary>
public record CrearClienteRequest(
    Guid IdPersonas,
    Guid IdCatGenero,
    Guid IdCatEstadoCivil,
    Guid IdCatNacionalidad,
    Guid IdCatProvinciaNacimiento,
    DateTime FechaNacimiento,
    Guid IdCatProvinciaResidencia,
    Guid IdCatCiudadResidencia,
    Guid IdCatOcupacion,
    string? NombreEmpresaTrabajo = null,
    Guid? IdCatProvinciaTrabajo = null,
    Guid? IdCatCiudadTrabajo = null,
    string? TelefonoTrabajo = null);
