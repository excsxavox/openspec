using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Dependencias agrupadas de casos de uso usados por el controlador de ficha de cliente.
/// </summary>
public interface IDependenciasFichaClienteCasosDeUso
{
    /// <summary>
    /// Caso de uso para consultar actividad reciente del cliente.
    /// </summary>
    IConsultarActividadRecienteCasoDeUso ConsultarActividadReciente { get; }

    /// <summary>
    /// Caso de uso para consultar datos del cliente por sponsor.
    /// </summary>
    IConsultarDatosClientePorSponsorCasoDeUso ConsultarDatosClientePorSponsor { get; }

    /// <summary>
    /// Caso de uso para consultar productos del cliente.
    /// </summary>
    IConsultarProductosClienteCasoDeUso ConsultarProductosCliente { get; }

    /// <summary>
    /// Caso de uso para consultar información completa del cliente.
    /// </summary>
    IConsultarInfoClienteCasoDeUso ConsultarInfoCliente { get; }

    /// <summary>
    /// Caso de uso para consultar el listado de clientes.
    /// </summary>
    IConsultarClientesListadoCasoDeUso ConsultarClientesListado { get; }

    /// <summary>
    /// Caso de uso para consultar pagos e instalmentos.
    /// </summary>
    IConsultarPagosInstalmentosCasoDeUso ConsultarPagosInstalmentos { get; }

    /// <summary>
    /// Caso de uso para consultar los sponsors de un cliente por su ID.
    /// </summary>
    IConsultarSponsorsPorClienteCasoDeUso ConsultarSponsorsPorCliente { get; }

    /// <summary>
    /// Caso de uso para obtener ficha de una venta (producto, contratante, facturación).
    /// </summary>
    IObtenerFichaVentaClienteCasoDeUso ObtenerFichaVentaCliente { get; }

    /// <summary>
    /// Caso de uso para obtener detalle de venta en formato estructurado (producto, contratante, facturacion, coberturas, especificaciones, bien asegurado).
    /// </summary>
    IObtenerDetalleVentaFichaClienteCasoDeUso ObtenerDetalleVentaFichaCliente { get; }

    /// <summary>
    /// Caso de uso para consultar contrapartes: si el cliente es titular devuelve el contratante; si es contratante devuelve la lista de titulares.
    /// </summary>
    IConsultarContrapartesFichaCasoDeUso ConsultarContrapartesFicha { get; }
}
