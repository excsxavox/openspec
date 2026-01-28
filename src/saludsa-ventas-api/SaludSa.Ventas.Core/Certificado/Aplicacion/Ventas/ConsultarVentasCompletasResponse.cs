using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO con información del contratante de la venta
/// Incluye datos del interviniente y del cliente completo
/// </summary>
public record ContratanteDto(
    Guid IdClientes,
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
    string? Celular);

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
    List<InmuebleDto> Inmuebles);
