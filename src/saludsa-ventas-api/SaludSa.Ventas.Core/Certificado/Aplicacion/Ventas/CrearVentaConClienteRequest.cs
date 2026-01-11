using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para crear/actualizar cliente y opcionalmente una venta
/// Si el cliente existe por cédula, se actualiza con los datos enviados
/// </summary>
public record CrearVentaConClienteRequest(
    // Datos del Cliente/Persona (campos opcionales para actualización parcial)
    ClienteVentaRequest? ClienteNuevo = null,
    
    // IDs de cliente existente (opcional si se crea nuevo cliente)
    Guid? IdClienteTipoContratanteExistente = null,
    Guid? IdClienteTipoTitularExistente = null,
    Guid? IdPersonaTipoFacturacionExistente = null,
    
    // Datos de la Venta (OPCIONAL - solo si se quiere crear venta)
    Guid? IdVentasPadre = null,
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    Guid? IdCatPeriodicidadPago = null,
    decimal? Monto = null,
    Guid? IdCatFormaPago = null,
    Guid? IdCatEtapa = null,
    Guid? IdCatEstado = null,
    Guid? IdCatTipoVenta = null,
    Guid? IdVendedor = null,
    Guid? IdJerarquiaZona = null,
    Guid? IdLugar = null,
    
    // Relaciones de la venta (OPCIONAL - solo si se crea venta)
    List<MetodoPagoCompletoRequest>? MetodosPago = null,
    List<DocumentoCompletoRequest>? Documentos = null,
    List<InmuebleCompletoRequest>? Inmuebles = null);

/// <summary>
/// Request para cliente (todos los campos opcionales para actualización parcial)
/// Solo NumeroIdentificacion es obligatorio para buscar/crear
/// </summary>
public record ClienteVentaRequest(
    // Datos de Persona (solo NumeroIdentificacion es obligatorio para buscar)
    Guid? IdCatTipoIdentificacion = null,
    string? NumeroIdentificacion = null, // OBLIGATORIO para buscar/crear
    string? Nombres = null,
    string? Apellidos = null,
    Guid? IdCatProvincia = null,
    Guid? IdCatCiudad = null,
    string? Direccion = null,
    string? Telefono = null,
    string? Celular = null,
    string? CorreoElectronico = null,
    
    // Datos de Cliente (opcionales para actualización parcial)
    Guid? IdCatGenero = null,
    Guid? IdCatEstadoCivil = null,
    Guid? IdCatNacionalidad = null,
    Guid? IdCatProvinciaNacimiento = null,
    DateTime? FechaNacimiento = null,
    Guid? IdCatProvinciaResidencia = null,
    Guid? IdCatCiudadResidencia = null,
    Guid? IdCatOcupacion = null,
    string? NombreEmpresaTrabajo = null,
    Guid? IdCatProvinciaTrabajo = null,
    Guid? IdCatCiudadTrabajo = null,
    string? TelefonoTrabajo = null,
    
    // Contactos opcionales
    List<ContactoCompletoRequest>? Contactos = null);
