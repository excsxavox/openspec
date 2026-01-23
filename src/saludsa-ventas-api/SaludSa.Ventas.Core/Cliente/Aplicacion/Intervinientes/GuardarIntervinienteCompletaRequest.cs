using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

/// <summary>
/// Request para guardar un interviniente completo (crear o actualizar) con todas sus relaciones
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// TODOS LOS CAMPOS SON OPCIONALES
/// </summary>
public record GuardarIntervinienteCompletaRequest(
    Guid? IdCompania = null,
    string? IdCatTipoIdentificacion = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    string? Direccion = null,
    string? Telefono = null,
    string? CorreoElectronico = null,
    Guid? IdIntervinientes = null,  // null o Guid.Empty = Creación, valor = Actualización
    string? NumeroIdentificacion = null,  // Nullable para permitir empresas
    string? Nombres = null,  // Nullable para permitir empresas
    string? Apellidos = null,  // Nullable para permitir empresas
    string? RazonSocial = null,  // Para empresas
    string? NombreComercial = null,  // Para empresas
    string? GiroNegocio = null,  // Para empresas
    string? Celular = null,
    
    // OPCIONAL siempre
    ClienteCompletoRequest? Cliente = null);

/// <summary>
/// Request para cliente completo (sin IdIntervinientes porque viene del padre)
/// TODOS LOS CAMPOS SON OPCIONALES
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
    string Telefonos,  // Mantener por compatibilidad
    string? Telefono2 = null,
    string? Telefono3 = null);

/// <summary>
/// Request para método de pago completo de cliente (sin IdClientes porque viene del padre)
/// </summary>
public record MetodoPagoClienteCompletoRequest(
    Guid? IdMetodosPago,  // null = nuevo, valor = actualizar existente
    string IdCatTipoMetodoPago,
    string? Observaciones = null,
    TarjetaCreditoRequest? TarjetaCredito = null,
    TransferenciaBancariaRequest? TransferenciaBancaria = null);
