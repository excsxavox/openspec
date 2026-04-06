using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear una zonificación de venta
/// </summary>
public class CrearZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly IProveedorContextoPerfilZonificacionVentaPort _proveedorContextoPerfil;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Crea el caso de uso con repositorio, proveedor de contexto de perfil y logger.
    /// </summary>
    public CrearZonificacionVentaCasoDeUso(
        IZonificacionVentaRepositorio repositorio,
        IProveedorContextoPerfilZonificacionVentaPort proveedorContextoPerfil,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _proveedorContextoPerfil = proveedorContextoPerfil
            ?? throw new ArgumentNullException(nameof(proveedorContextoPerfil));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Crea una nueva zonificación de venta
    /// </summary>
    /// <param name="idUsuarioActor">Usuario autenticado que registra la operación (permisos y perfil en <c>ZonificacionVenta</c>).</param>
    public async Task<Resultado<CrearZonificacionVentaResponse>> EjecutarAsync(
        CrearZonificacionVentaRequest request,
        Guid idCompania,
        Guid? idUsuarioActor,
        string usuarioCreacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ahora = DateTime.UtcNow;
            var contextoPerfil = await _proveedorContextoPerfil.ObtenerParaUsuarioAsync(
                idUsuarioActor ?? Guid.Empty,
                cancellationToken).ConfigureAwait(false);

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
                IdCompania = idCompania,
                IdPerfil = contextoPerfil.IdPerfil,
                CodigoPerfil = contextoPerfil.CodigoPerfil,
                FechaInicioCambio = ahora,
                FechaFinCambio = null
            };

            var resultado = await _repositorio.CrearAsync(zonificacion, cancellationToken).ConfigureAwait(false);

            var response = new CrearZonificacionVentaResponse(
                IdZonificacionVenta: resultado.IdZonificacionVenta,
                IdLugar: resultado.IdLugar,
                IdUsuario: resultado.IdUsuario,
                Activo: resultado.Activo,
                FechaCreacion: resultado.FechaCreacion,
                IdCompania: resultado.IdCompania,
                Mensaje: "Zonificación de venta creada exitosamente",
                IdPerfil: resultado.IdPerfil,
                CodigoPerfil: resultado.CodigoPerfil,
                FechaInicioCambio: resultado.FechaInicioCambio,
                FechaFinCambio: resultado.FechaFinCambio);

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
