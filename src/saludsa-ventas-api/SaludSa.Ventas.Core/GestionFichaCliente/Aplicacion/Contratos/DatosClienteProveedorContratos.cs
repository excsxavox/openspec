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

