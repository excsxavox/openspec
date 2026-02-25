namespace SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

/// <summary>
/// Request para obtener métodos de pago de un cliente por número de identificación y compañía.
/// </summary>
/// <param name="NumeroIdentificacion">Número de identificación (cédula) del cliente.</param>
/// <param name="IdCompania">ID de la compañía para filtrar los métodos de pago registrados en esa compañía.</param>
public record ObtenerMetodosPagoPorCedulaRequest(
    string NumeroIdentificacion,
    Guid IdCompania);
