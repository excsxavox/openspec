namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;

/// <summary>
/// Request para actualizar un cliente existente
/// </summary>
public record ActualizarClienteRequest(
    Guid IdClientes,
    string IdCatGenero,
    string IdCatEstadoCivil,
    string IdCatNacionalidad,
    string IdCatProvinciaNacimiento,
    DateTime FechaNacimiento,
    string IdCatProvinciaResidencia,
    string IdCatCiudadResidencia,
    string IdCatOcupacion,
    string? NombreEmpresaTrabajo = null,
    string? IdCatProvinciaTrabajo = null,
    string? IdCatCiudadTrabajo = null,
    string? TelefonoTrabajo = null);
