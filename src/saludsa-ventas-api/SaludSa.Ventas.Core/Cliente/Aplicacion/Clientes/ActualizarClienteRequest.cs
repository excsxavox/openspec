namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para actualizar un cliente existente
/// </summary>
public record ActualizarClienteRequest(
    Guid IdClientes,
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
