namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO con información del titular de la venta
/// Incluye datos del interviniente y del cliente completo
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
    string? Celular,
    // Datos del cliente (para formulario completo)
    string? IdCatGenero = null,
    string? IdCatEstadoCivil = null,
    string? IdCatNacionalidad = null,
    string? IdCatProvinciaNacimiento = null,
    DateTime? FechaNacimiento = null,
    string? IdCatProvinciaResidencia = null,
    string? IdCatCiudadResidencia = null,
    string? IdCatOcupacion = null,
    string? NombreEmpresaTrabajo = null,
    string? IdCatProvinciaTrabajo = null,
    string? IdCatCiudadTrabajo = null,
    string? TelefonoTrabajo = null,
    // Datos adicionales del interviniente
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    string? Direccion = null);
