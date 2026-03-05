namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener los detalles activos de un catálogo maestro por su código.
/// </summary>
/// <param name="Codigo">Código del catálogo maestro (ej: TIPO_REPORTE_DETALLE_PAGOS).</param>
/// <param name="IdCompania">Opcional. Si es null, se busca el catálogo global (IdCompania null en BD).</param>
public record ObtenerDetallesPorCodigoMaestroRequest(string Codigo, Guid? IdCompania = null);
