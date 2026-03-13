namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

/// <summary>
/// Request para consultar datos básicos del cliente para el proveedor.
/// </summary>
public record ConsultarDatosClienteProveedorRequest(
    string NumeroIdentificacion);

/// <summary>
/// Response con datos básicos del cliente para el proveedor.
/// </summary>
public record DatosClienteProveedorResponse(
    string Nombre,
    string NumeroIdentificacion,
    string Correo,
    string Telefonos);

/// <summary>
/// Response con datos de contacto del cliente titular de la venta consultada por IdContratoAffinity.
/// </summary>
/// <param name="IdContratoAffinity">Identificador del contrato en Affinity.</param>
/// <param name="Correo">Correo electrónico del contacto.</param>
/// <param name="Telefonos">Teléfonos del contacto.</param>
public record ContactoVentaClienteResponse(
    long IdContratoAffinity,
    string Correo,
    string Telefonos);

