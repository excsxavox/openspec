namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO base con información común de interviniente y cliente
/// </summary>
public record ClienteIntervinienteDtoBase(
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
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    string? Direccion = null) : ClienteIntervinienteDtoBase(
        IdClientes,
        IdIntervinientes,
        NumeroIdentificacion,
        TipoIdentificacion,
        Nombres,
        Apellidos,
        NombreCompleto,
        CorreoElectronico,
        Telefono,
        Celular,
        IdCatGenero,
        IdCatEstadoCivil,
        IdCatNacionalidad,
        IdCatProvinciaNacimiento,
        FechaNacimiento,
        IdCatProvinciaResidencia,
        IdCatCiudadResidencia,
        IdCatOcupacion,
        NombreEmpresaTrabajo,
        IdCatProvinciaTrabajo,
        IdCatCiudadTrabajo,
        TelefonoTrabajo,
        IdCatProvincia,
        IdCatCiudad,
        Direccion)
{
    /// <summary>
    /// Crea un TitularDto a partir del DTO base de cliente/interviniente.
    /// </summary>
    /// <param name="baseDto">DTO base con datos de cliente e interviniente.</param>
    /// <returns>Instancia de TitularDto.</returns>
    public static TitularDto FromBase(ClienteIntervinienteDtoBase baseDto)
    {
        return new TitularDto(
            baseDto.IdClientes,
            baseDto.IdIntervinientes,
            baseDto.NumeroIdentificacion,
            baseDto.TipoIdentificacion,
            baseDto.Nombres,
            baseDto.Apellidos,
            baseDto.NombreCompleto,
            baseDto.CorreoElectronico,
            baseDto.Telefono,
            baseDto.Celular,
            baseDto.IdCatGenero,
            baseDto.IdCatEstadoCivil,
            baseDto.IdCatNacionalidad,
            baseDto.IdCatProvinciaNacimiento,
            baseDto.FechaNacimiento,
            baseDto.IdCatProvinciaResidencia,
            baseDto.IdCatCiudadResidencia,
            baseDto.IdCatOcupacion,
            baseDto.NombreEmpresaTrabajo,
            baseDto.IdCatProvinciaTrabajo,
            baseDto.IdCatCiudadTrabajo,
            baseDto.TelefonoTrabajo,
            baseDto.IdCatProvincia,
            baseDto.IdCatCiudad,
            baseDto.Direccion);
    }
}
