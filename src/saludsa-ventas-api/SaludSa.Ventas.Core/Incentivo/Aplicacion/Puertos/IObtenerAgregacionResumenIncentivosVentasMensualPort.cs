using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida: agrega ventas del mes y zonificación para el resumen por ventas (sin gRPC Usuarios).
/// </summary>
public interface IObtenerAgregacionResumenIncentivosVentasMensualPort
{
    /// <summary>
    /// Filas agregadas ordenadas por <see cref="ResumenIncentivosVentasMensualFilaAgregadaDto.IdUsuario"/>.
    /// </summary>
    Task<List<ResumenIncentivosVentasMensualFilaAgregadaDto>> ObtenerFilasAgregadasAsync(
        ConsultarResumenIncentivosVentasMensualContextoAgregacionDto contexto,
        CancellationToken cancellationToken = default);
}
