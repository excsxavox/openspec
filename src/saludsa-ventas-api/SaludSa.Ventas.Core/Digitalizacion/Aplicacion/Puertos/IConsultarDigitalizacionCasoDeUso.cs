using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada (hexagonal) para la consulta de ventas de digitalización.
/// La implementación orquesta: búsqueda de clientes por identificación, resolución de estados/productos/planes vía catálogos,
/// consulta de ventas con cliente y enriquecimiento con número de certificado y cantidad de documentos por venta.
/// </summary>
public interface IConsultarDigitalizacionCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de ventas para digitalización: aplica filtros, resuelve catálogos (estados, grupos/productos/planes),
    /// consulta ventas y enriquece cada venta con NumeroCertificado y CantidadDocumentos.
    /// </summary>
    /// <param name="solicitud">Filtros ya normalizados (sponsor, estados, fechas, identificación titular, zonificación, productos/planes)</param>
    /// <param name="idCompania">ID de compañía para filtrar; provisto por la API desde sponsor o token</param>
    /// <param name="pagina">Número de página (opcional; si no se indica no se pagina)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta paginada o lista completa de ventas con cliente, NumeroCertificado y CantidadDocumentos</returns>
    /// <exception cref="InvalidOperationException">Cuando no se puede resolver ningún estado desde el catálogo para los códigos enviados</exception>
    Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarDigitalizacionSolicitud solicitud,
        Guid? idCompania,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default);
}
