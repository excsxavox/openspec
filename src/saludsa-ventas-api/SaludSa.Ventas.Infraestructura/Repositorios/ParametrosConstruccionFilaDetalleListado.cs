using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Parámetros compartidos para construir una fila de detalle listado de incentivos por puntos por vendedor
/// (<see cref="IncentivosPuntosConsultaRepositorio"/>).
/// </summary>
internal sealed record ParametrosConstruccionFilaDetalleListado(
    IReadOnlyList<ReferenciasCatalogoPuntosDto> ReferenciasCatalogo,
    IncentivosPuntosContextoParametros Contexto,
    IncentivosPuntosAgrupacionCatalogo CatalogoAgrupacion,
    (Dictionary<int, decimal> PuntosPorIdProducto, Dictionary<int, decimal> PuntosUpgradePorIdProducto) MapasReglaMotor,
    Dictionary<(Guid IdUsuario, Guid IdLugar), ZonificacionVentaEntidad> ZonasPorUsuarioLugar,
    List<ZonificacionVentaEntidad> Zonificaciones,
    Guid IdCompania);
