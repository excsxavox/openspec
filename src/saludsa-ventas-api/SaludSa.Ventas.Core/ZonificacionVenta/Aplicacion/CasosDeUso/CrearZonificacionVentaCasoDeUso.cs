using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una zonificación de venta
/// </summary>
public class CrearZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public CrearZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Crea una nueva zonificación de venta
    /// </summary>
    public async Task<Resultado<CrearZonificacionVentaResponse>> EjecutarAsync(
        CrearZonificacionVentaRequest request,
        Guid idCompania,
        string usuarioCreacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Nota: Se permite crear múltiples zonificaciones para el mismo usuario y lugar
            // La lógica de negocio siempre usa la más reciente (por FechaCreacion)

            var ahora = DateTime.UtcNow;
            var zonificacion = new Entidades.ZonificacionVenta
            {
                IdZonificacionVenta = Guid.NewGuid(),
                IdLugar = request.IdLugar,
                IdUsuario = request.IdUsuario,
                Activo = true,
                FechaCreacion = ahora,
                FechaModificacion = ahora,
                UsuarioCreacion = usuarioCreacion,
                UsuarioModificacion = usuarioCreacion,
                IdCompania = idCompania
            };

            var resultado = await _repositorio.CrearAsync(zonificacion, cancellationToken);

            var response = new CrearZonificacionVentaResponse(
                IdZonificacionVenta: resultado.IdZonificacionVenta,
                IdLugar: resultado.IdLugar,
                IdUsuario: resultado.IdUsuario,
                Activo: resultado.Activo,
                FechaCreacion: resultado.FechaCreacion,
                IdCompania: resultado.IdCompania,
                Mensaje: "Zonificación de venta creada exitosamente");

            return Resultado<CrearZonificacionVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            var innerMessage = ex.InnerException?.Message ?? "Sin detalle";
            var innerInnerMessage = ex.InnerException?.InnerException?.Message ?? "";
            var errorCompleto = $"{ex.Message} | Inner: {innerMessage} | InnerInner: {innerInnerMessage}";
            
            _loggerEventGrid.Error(
                "Error al crear zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "ErrorCompleto", errorCompleto }
                });
            return Resultado<CrearZonificacionVentaResponse>.Fallo($"Error al crear zonificación: {errorCompleto}");
        }
    }
}
