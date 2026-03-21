using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Request para guardar un interviniente completo (crear o actualizar) con todas sus relaciones
/// </summary>
public record GuardarIntervinienteCompletaRequest(
    Guid? IdIntervinientes,  // null o Guid.Empty = Creación, valor = Actualización
    Guid IdCompania,
    string IdCatTipoIdentificacion,
    string? NumeroIdentificacion,
    string? Nombres,
    string? Apellidos,
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string? RazonSocial = null,
    string? NombreComercial = null,
    string? GiroNegocio = null,
    string? Telefono = null,
    string? CorreoElectronico = null,
    string? Celular = null,
    DateTime? FechaFallecimiento = null,
    
    // OBLIGATORIO en creación, OPCIONAL en actualización
    ClienteCompletoRequest? Cliente = null,
    List<ContactoCompletoRequest>? Contactos = null,
    List<MetodoPagoClienteCompletoRequest>? MetodosPago = null);

/// <summary>
/// Request para cliente completo (sin IdIntervinientes porque viene del padre)
/// </summary>
public record ClienteCompletoRequest(
    Guid? IdClientes = null,  // null = nuevo, valor = actualizar existente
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
    
    // OPCIONAL siempre
    List<ContactoCompletoRequest>? Contactos = null,
    List<MetodoPagoClienteCompletoRequest>? MetodosPago = null);

/// <summary>
/// Request para contacto completo (sin IdClientes porque viene del padre)
/// </summary>
public record ContactoCompletoRequest(
    Guid? IdContactos,  // null = nuevo, valor = actualizar existente
    string IdCatTipoContacto,  // Catálogo: TipoContacto (Contacto, Representante Legal)
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefonos);  // Mantener por compatibilidad

/// <summary>
/// Request para método de pago completo de cliente (sin IdClientes porque viene del padre)
/// </summary>
public record MetodoPagoClienteCompletoRequest(
    Guid? IdMetodosPago,  // null = nuevo, valor = actualizar existente
    string IdCatTipoMetodoPago,
    string? Observaciones = null,
    TarjetaCreditoRequest? TarjetaCredito = null,
    TransferenciaBancariaRequest? TransferenciaBancaria = null);
