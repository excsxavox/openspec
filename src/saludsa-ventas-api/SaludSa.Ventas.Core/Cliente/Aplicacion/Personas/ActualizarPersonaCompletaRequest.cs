using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

/// <summary>
/// Request para actualización parcial de una persona completa
/// Solo se actualizan los campos que vengan en el request (no null)
/// Los campos que no vengan se mantienen como están en la base de datos
/// </summary>
public class ActualizarPersonaCompletaRequest
{
    // Campos OBLIGATORIOS (solo IDs para identificar la persona)
    public Guid IdPersonas { get; set; }  // Se asigna automáticamente desde la ruta - no requiere venir en el body
    public Guid IdCompania { get; set; }  // Requerido - para validación de pertenencia
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? IdCatTipoIdentificacion { get; set; }
    public string? NumeroIdentificacion { get; set; }
    public string? Nombres { get; set; }
    public string? Apellidos { get; set; }
    public string? IdCatProvincia { get; set; }
    public string? IdCatCiudad { get; set; }
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public string? Celular { get; set; }
    public string? CorreoElectronico { get; set; }
    
    // Cliente OPCIONAL (solo se actualiza si viene)
    // Si viene con ID → actualizar cliente existente
    // Si viene sin ID → crear nuevo cliente
    // Si no viene → no tocar el cliente existente
    public ActualizarClienteRequest? Cliente { get; set; }
}

/// <summary>
/// Request para actualización parcial de cliente
/// </summary>
public class ActualizarClienteRequest
{
    // ID OBLIGATORIO si se quiere actualizar un cliente existente
    // Si es null, se crea un nuevo cliente
    public Guid? IdClientes { get; set; }
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? IdCatGenero { get; set; }
    public string? IdCatEstadoCivil { get; set; }
    public string? IdCatNacionalidad { get; set; }
    public string? IdCatProvinciaNacimiento { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? IdCatProvinciaResidencia { get; set; }
    public string? IdCatCiudadResidencia { get; set; }
    public string? IdCatOcupacion { get; set; }
    public string? NombreEmpresaTrabajo { get; set; }
    public string? IdCatProvinciaTrabajo { get; set; }
    public string? IdCatCiudadTrabajo { get; set; }
    public     string? TelefonoTrabajo { get; set; }
    
    // Lista de contactos OPCIONAL (solo se actualiza si viene)
    // Si viene un item con ID → actualizar ese contacto
    // Si viene un item sin ID → crear nuevo contacto
    // Si no viene la lista → no tocar los contactos existentes
    public List<ActualizarContactoRequest>? Contactos { get; set; }
    
    // Lista de métodos de pago OPCIONAL (solo se actualiza si viene)
    // Si viene un item con ID → actualizar ese método de pago
    // Si viene un item sin ID → crear nuevo método de pago
    // Si no viene la lista → no tocar los métodos de pago existentes
    public List<ActualizarMetodoPagoClientePersonaRequest>? MetodosPago { get; set; }
}

/// <summary>
/// Request para actualización parcial de contacto
/// </summary>
public class ActualizarContactoRequest
{
    // ID OBLIGATORIO si se quiere actualizar un contacto existente
    // Si es null, se crea un nuevo contacto
    public Guid? IdContactos { get; set; }
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? Identificacion { get; set; }
    public string? Nombres { get; set; }
    public string? Apellidos { get; set; }
    public string? Correo { get; set; }
    public string? Telefono1 { get; set; }
    public string? Telefono2 { get; set; }
    public string? Telefono3 { get; set; }
}

/// <summary>
/// Request para actualización parcial de método de pago de cliente dentro del contexto de actualización de persona
/// </summary>
public class ActualizarMetodoPagoClientePersonaRequest
{
    // ID OBLIGATORIO si se quiere actualizar un método de pago existente
    // Si es null, se crea un nuevo método de pago
    public Guid? IdMetodosPago { get; set; }
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? IdCatTipoMetodoPago { get; set; }
    public string? Observaciones { get; set; }
    public TarjetaCreditoRequest? TarjetaCredito { get; set; }
    public TransferenciaBancariaRequest? TransferenciaBancaria { get; set; }
}
