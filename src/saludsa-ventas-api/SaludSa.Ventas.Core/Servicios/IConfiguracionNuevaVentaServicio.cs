using SaludSa.Ventas.Core.Contratos.NuevaVenta;

namespace SaludSa.Ventas.Core.Servicios;

/// <summary>
/// Servicio para obtener configuraciones del formulario de nueva venta
/// </summary>
public interface IConfiguracionNuevaVentaServicio
{
    /// <summary>
    /// Obtiene la configuración del formulario para consultar cliente.
    /// </summary>
    /// <param name="codigo">Código de parametrización (ej: "CONSULTAR CLIENTE"). Cuando Origen=Blob se usa para consultar ParametrizacionVentana. Opcional.</param>
    Task<ConsultarClienteConfigRespuesta> ObtenerConfigConsultarClienteAsync(string? codigo = null);

    /// <summary>
    /// Obtiene la configuración del card de agencia.
    /// </summary>
    /// <param name="codigo">Código de parametrización en base (ej: "AGENCIA CARD"). Cuando Origen=Blob se usa para consultar ParametrizacionVentana. Opcional.</param>
    Task<AgenciaCardConfigRespuesta> ObtenerConfigAgenciaCardAsync(string? codigo = null);

    /// <summary>
    /// Obtiene los grupos de productos según el tipo de cliente.
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip, empresas</param>
    /// <param name="codigo">Código de parametrización (ej: "GRUPOS PRODUCTOS"). Cuando Origen=Blob se usa para consultar ParametrizacionVentana. Opcional.</param>
    Task<GruposProductosConfigRespuesta> ObtenerGruposProductosAsync(string tipoCliente, string? codigo = null);

    /// <summary>
    /// Obtiene la configuración de un formulario dinámico.
    /// </summary>
    /// <param name="tipo">Tipo de formulario: datosContratante, datosBien, datosFacturacion</param>
    /// <param name="tipoCliente">Tipo de cliente: NATURAL o JURIDICO (default: NATURAL)</param>
    /// <param name="tipoProducto">Tipo de producto: PERSONA o BIENES. Solo aplica para cliente JURIDICO</param>
    /// <param name="codigo">Código de parametrización (ej: "DATOS BIEN", "DATOS CONTRATANTE"). Cuando Origen=Blob se usa para consultar ParametrizacionVentana. Opcional.</param>
    /// <exception cref="ArgumentException">Cuando el tipo de formulario no es válido</exception>
    Task<FormularioDinamicoConfigRespuesta> ObtenerConfigFormularioAsync(string tipo, string tipoCliente = "NATURAL", string? tipoProducto = null, string? codigo = null);

    /// <summary>
    /// Obtiene los planes disponibles según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip, empresas</param>
    Task<List<PlanDisponibleRespuesta>> ObtenerPlanesDisponiblesAsync(string tipoCliente);

    /// <summary>
    /// Obtiene los planes de hogar según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, empresas</param>
    Task<List<PlanHogarRespuesta>> ObtenerPlanesHogarAsync(string tipoCliente);
}
