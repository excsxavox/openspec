using System.Text.Json;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar ventas con filtros y paginación opcional
/// </summary>
public class ConsultarVentasCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ConsultarVentasCasoDeUso(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de ventas. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<VentaDto>> EjecutarAsync(
        ConsultarVentasRequest request,
        Guid? idCompania,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            // Nota: IdCompania puede ser null cuando se busca por número de identificación
            var filtros = new ConsultarVentasFiltros(
                IdCompania: idCompania,
                IdVentas: request.IdVentas,
                IdCliente: request.IdCliente,
                IdsClientes: request.IdsClientes, // Lista de clientes para búsqueda por número de identificación
                IdInterviniente: request.IdInterviniente,  // Mantener compatibilidad hacia atrás
                IdCatEtapa: request.IdCatEtapa,
                IdCatEstado: request.IdCatEstado,
                IdCatTipoVenta: request.IdCatTipoVenta,
                IdVendedor: request.IdVendedor,
                IdGrupoProducto: request.IdGrupoProducto,
                IdProducto: request.IdProducto,
                IdPlan: request.IdPlan,
                MontoMinimo: request.MontoMinimo,
                MontoMaximo: request.MontoMaximo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta,
                FechaVentaDesde: request.FechaVentaDesde,
                FechaVentaHasta: request.FechaVentaHasta);

            RespuestaConsultaRepositorio<VentaDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (ventas, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var ventasDto = ventas.Select(v => MapearADto(v)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<VentaDto>.ConPaginacion(
                    datos: ventasDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var ventas = await _repositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var ventasDto = ventas.Select(v => MapearADto(v)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<VentaDto>.SinPaginacion(ventasDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }

    private static VentaDto MapearADto(Venta venta)
    {
        return new VentaDto(
            IdVentas: venta.IdVentas,
            IdVentasPadre: venta.IdVentasPadre,
            IdCompania: venta.IdCompania,
            IdClienteTipoContratante: venta.IdClienteTipoContratante,
            IdClienteTipoTitular: venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: venta.IdIntervinienteTipoFacturacion,
            IdIntervinienteEmpresa: venta.IdIntervinienteEmpresa,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdMetodosPago: ParsearIdMetodosPago(venta.IdMetodosPago), // Parsear JSON string a List<Guid>?
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            FechaVenta: venta.FechaVenta,
            Activo: venta.Activo,
            FechaCreacion: venta.FechaCreacion,
            FechaModificacion: venta.FechaModificacion,
            FechaEliminacion: venta.FechaEliminacion,
            UsuarioCreacion: venta.UsuarioCreacion,
            UsuarioModificacion: venta.UsuarioModificacion,
            UsuarioEliminacion: venta.UsuarioEliminacion);
    }

    /// <summary>
    /// Parsea IdMetodosPago (JSON string) a List<Guid>?
    /// </summary>
    private static List<Guid>? ParsearIdMetodosPago(string? idMetodosPagoJson)
    {
        if (string.IsNullOrWhiteSpace(idMetodosPagoJson))
        {
            return null;
        }

        try
        {
            var ids = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);
            return ids;
        }
        catch
        {
            // Si falla el parseo, retornar null
            return null;
        }
    }
}
