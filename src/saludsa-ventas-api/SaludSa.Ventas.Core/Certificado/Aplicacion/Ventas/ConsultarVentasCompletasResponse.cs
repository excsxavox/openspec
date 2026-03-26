using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO con información del contratante de la venta
/// Incluye datos del interviniente y del cliente completo
/// </summary>
public record ContratanteDto : ClienteIntervinienteDtoBase
{
    public string? RazonSocial { get; init; }
    public string? GiroNegocio { get; init; }
    
    public ContratanteDto(
        Guid IdClientes,
        Guid IdIntervinientes,
        string? NumeroIdentificacion,
        string? TipoIdentificacion,
        string? Nombres,
        string? Apellidos,
        string? NombreCompleto,
        string? RazonSocial,
        string? GiroNegocio,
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
        string? Direccion = null)
        : base(IdClientes, IdIntervinientes, NumeroIdentificacion, TipoIdentificacion, 
                Nombres, Apellidos, NombreCompleto, CorreoElectronico, Telefono, Celular,
                IdCatGenero, IdCatEstadoCivil, IdCatNacionalidad, IdCatProvinciaNacimiento,
                FechaNacimiento, IdCatProvinciaResidencia, IdCatCiudadResidencia, IdCatOcupacion,
                NombreEmpresaTrabajo, IdCatProvinciaTrabajo, IdCatCiudadTrabajo, TelefonoTrabajo,
                IdCatProvincia, IdCatCiudad, Direccion)
    {
        this.RazonSocial = RazonSocial;
        this.GiroNegocio = GiroNegocio;
    }

    /// <summary>
    /// Crea un ContratanteDto a partir del DTO base y los campos específicos del contratante.
    /// </summary>
    /// <param name="baseDto">DTO base con datos de cliente e interviniente.</param>
    /// <param name="razonSocial">Razón social del contratante.</param>
    /// <param name="giroNegocio">Giro de negocio del contratante.</param>
    /// <returns>Instancia de ContratanteDto.</returns>
    public static ContratanteDto FromBase(
        ClienteIntervinienteDtoBase baseDto,
        string? razonSocial,
        string? giroNegocio)
    {
        return new ContratanteDto(
            baseDto.IdClientes,
            baseDto.IdIntervinientes,
            baseDto.NumeroIdentificacion,
            baseDto.TipoIdentificacion,
            baseDto.Nombres,
            baseDto.Apellidos,
            baseDto.NombreCompleto,
            razonSocial,
            giroNegocio,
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

/// <summary>
/// DTO con información del facturador de la venta
/// </summary>
public record FacturacionDto(
    Guid IdIntervinientes,
    string? NumeroIdentificacion,
    string? TipoIdentificacion,
    string? Nombres,
    string? Apellidos,
    string? NombreCompleto,
    string? RazonSocial,
    string? CorreoElectronico,
    string? Telefono,
    string? Celular,
    string? IdCatProvincia,
    string? IdCatCiudad,
    string? Direccion);

/// <summary>
/// DTO de venta completa con todas sus relaciones para consultas
/// </summary>
public record VentaCompletaDto(
    VentaDto Venta,
    TitularDto? Titular,
    ContratanteDto? Contratante,
    FacturacionDto? Facturacion,
    List<MetodoPagoDto> MetodosPago,
    List<DocumentoDto> Documentos,
    List<InmuebleDto> Inmuebles,
    List<ContactoDto> Contactos);
