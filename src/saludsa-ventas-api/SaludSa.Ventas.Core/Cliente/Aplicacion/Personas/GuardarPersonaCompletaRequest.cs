using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para guardar una persona completa (crear o actualizar) con todas sus relaciones
/// </summary>
public record GuardarPersonaCompletaRequest(
    Guid? IdPersonas,  // null o Guid.Empty = Creación, valor = Actualización
    Guid IdCompania,
    string IdCatTipoIdentificacion,
    string Nombres,
    string Apellidos,
    string IdCatProvincia,
    string IdCatCiudad,
    string Direccion,
    string Telefono,
    string CorreoElectronico = "",
    
    // OPCIONALES (deben ir después de los requeridos)
    string? NumeroIdentificacion = null,  // Opcional (solo requerido para contratante)
    string? Celular = null,
    
    // OPCIONAL siempre
    ClienteCompletoRequest? Cliente = null);

/// <summary>
/// Request para cliente completo (sin IdPersonas porque viene del padre)
/// </summary>
public record ClienteCompletoRequest(
    Guid? IdClientes,  // null = nuevo, valor = actualizar existente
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
    string? TelefonoTrabajo = null,
    
    // OPCIONAL siempre
    List<ContactoCompletoRequest>? Contactos = null,
    List<MetodoPagoClienteCompletoRequest>? MetodosPago = null);

/// <summary>
/// Request para contacto completo (sin IdClientes porque viene del padre)
/// </summary>
public record ContactoCompletoRequest(
    Guid? IdContactos,  // null = nuevo, valor = actualizar existente
    string Identificacion,
    string Nombres,
    string Apellidos,
    string Correo,
    string Telefono1,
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
