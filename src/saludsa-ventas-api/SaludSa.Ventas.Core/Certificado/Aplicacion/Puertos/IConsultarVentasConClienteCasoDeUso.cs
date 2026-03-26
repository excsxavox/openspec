using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar ventas con información de clientes
/// </summary>
public interface IConsultarVentasConClienteCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de ventas con información de clientes y filtros opcionales
    /// </summary>
    /// <param name="request">Request con los filtros de consulta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con las ventas encontradas</returns>
    Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasConFiltrosClienteRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la consulta de ventas con request de ventas directo (filtros ya resueltos).
    /// Usado por el caso de uso de digitalización y por el servicio gRPC de digitalización, que construyen
    /// <see cref="ConsultarVentasRequest"/> desde sus propios filtros (estados, IdsGrupoProducto, IdsPlan, etc.).
    /// </summary>
    /// <param name="request">Request con filtros de ventas (IdsCatEstado, IdsGrupoProducto, IdsProducto, IdsPlan, IdJerarquiaZona, IdLugar, fechas, IdsClientes)</param>
    /// <param name="idCompania">ID de compañía para filtrar</param>
    /// <param name="pagina">Página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con las ventas encontradas (paginada o lista completa según pagina/tamanoPagina)</returns>
    Task<RespuestaConsultaRepositorio<VentaConClienteDto>> EjecutarAsync(
        ConsultarVentasRequest request,
        Guid? idCompania,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default);
}
