using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;
using SaludSa.Nexsa.Core.Puertos;

namespace SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para listar transacciones con filtros dinámicos y paginación opcional.
/// </summary>
public class ListarTransaccionesCasoDeUso
{
    private readonly ITransaccionRepositorio _transaccionRepositorio;

    /// <summary>
    /// Inicializa el caso de uso.
    /// </summary>
    public ListarTransaccionesCasoDeUso(ITransaccionRepositorio transaccionRepositorio)
    {
        _transaccionRepositorio = transaccionRepositorio ?? throw new ArgumentNullException(nameof(transaccionRepositorio));
    }

    /// <summary>
    /// Ejecuta la consulta de transacciones.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<TransaccionDto>> EjecutarAsync(
        ConsultarTransaccionesRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        if (pagina.HasValue && tamanoPagina.HasValue)
        {
            var (datos, totalRegistros) = await _transaccionRepositorio.ConsultarAsync(
                request, pagina.Value, tamanoPagina.Value, cancellationToken);
            var dtos = datos.Select(MapearADto).ToList();
            return RespuestaConsultaRepositorio<TransaccionDto>.ConPaginacion(
                dtos, totalRegistros, pagina.Value, tamanoPagina.Value);
        }

        var lista = await _transaccionRepositorio.ConsultarSinPaginacionAsync(request, cancellationToken);
        var items = lista.Select(MapearADto).ToList();
        return RespuestaConsultaRepositorio<TransaccionDto>.SinPaginacion(items);
    }

    private static TransaccionDto MapearADto(Transaccion t) =>
        new(
            t.IdTransaccion,
            t.IdProducto,
            t.Producto?.Nombre,
            t.Monto,
            t.FechaTransaccion,
            t.Descripcion,
            t.Estado,
            t.Activo,
            t.FechaCreacion,
            t.FechaModificacion
        );
}
