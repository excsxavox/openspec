using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar una zonificación de venta
/// </summary>
public class ActualizarZonificacionVentaCasoDeUso
{
    private readonly IZonificacionVentaRepositorio _repositorio;
    private readonly IProveedorContextoPerfilZonificacionVentaPort _proveedorContextoPerfil;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Crea el caso de uso con repositorio, proveedor de contexto de perfil y logger.
    /// </summary>
    public ActualizarZonificacionVentaCasoDeUso(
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
    /// Actualiza una zonificación de venta existente (actualización parcial).
    /// Si cambia lugar o usuario asignado, cierra la vigencia de la fila actual y crea una nueva con intervalo abierto.
    /// </summary>
    /// <param name="idUsuarioActor">Usuario autenticado que realiza el cambio (contexto de perfil y códigos).</param>
    public async Task<Resultado<ActualizarZonificacionVentaResponse>> EjecutarAsync(
        Guid idZonificacionVenta,
        ActualizarZonificacionVentaRequest request,
        Guid? idUsuarioActor,
        string usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zonificacion = await _repositorio.ObtenerPorIdConTrackingAsync(
                    idZonificacionVenta,
                    cancellationToken)
                .ConfigureAwait(false);

            if (zonificacion == null)
            {
                return Resultado<ActualizarZonificacionVentaResponse>.Fallo(
                    $"No se encontró la zonificación de venta con ID {idZonificacionVenta}");
            }

            var idLugarObjetivo = request.IdLugar ?? zonificacion.IdLugar;
            var idUsuarioObjetivo = request.IdUsuario ?? zonificacion.IdUsuario;
            var huboCambioEsquema =
                (request.IdLugar.HasValue && request.IdLugar.Value != zonificacion.IdLugar)
                || (request.IdUsuario.HasValue && request.IdUsuario.Value != zonificacion.IdUsuario);

            if (huboCambioEsquema)
            {
                var contextoPerfil = await _proveedorContextoPerfil.ObtenerParaUsuarioAsync(
                        idUsuarioActor ?? Guid.Empty,
                        cancellationToken)
                    .ConfigureAwait(false);
                var fechaCambioEsquema = DateTime.UtcNow;

                var parametrosCambioEsquema = new CambioEsquemaZonificacionVentaParametros(
                    idLugarObjetivo,
                    idUsuarioObjetivo,
                    fechaCambioEsquema,
                    contextoPerfil.IdPerfil,
                    contextoPerfil.CodigoPerfil,
                    usuarioModificacion);
                var nueva = await _repositorio
                    .CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
                        zonificacion,
                        parametrosCambioEsquema,
                        cancellationToken)
                    .ConfigureAwait(false);

                var responseCambio = new ActualizarZonificacionVentaResponse(
                    IdZonificacionVenta: nueva.IdZonificacionVenta,
                    IdLugar: nueva.IdLugar,
                    IdUsuario: nueva.IdUsuario,
                    Activo: nueva.Activo,
                    FechaModificacion: nueva.FechaModificacion,
                    Mensaje: "Zonificación actualizada por cambio de esquema (nueva vigencia registrada)",
                    IdPerfil: nueva.IdPerfil,
                    CodigoPerfil: nueva.CodigoPerfil,
                    FechaInicioCambio: nueva.FechaInicioCambio,
                    FechaFinCambio: nueva.FechaFinCambio,
                    ReemplazoPorCambioEsquema: true);

                return Resultado<ActualizarZonificacionVentaResponse>.Exito(responseCambio);
            }

            if (request.IdLugar.HasValue)
                zonificacion.IdLugar = request.IdLugar.Value;

            if (request.IdUsuario.HasValue)
                zonificacion.IdUsuario = request.IdUsuario.Value;

            if (request.Activo.HasValue)
                zonificacion.Activo = request.Activo.Value;

            zonificacion.FechaModificacion = DateTime.UtcNow;
            zonificacion.UsuarioModificacion = usuarioModificacion;

            var resultado = await _repositorio.ActualizarAsync(zonificacion, cancellationToken).ConfigureAwait(false);

            var response = new ActualizarZonificacionVentaResponse(
                IdZonificacionVenta: resultado.IdZonificacionVenta,
                IdLugar: resultado.IdLugar,
                IdUsuario: resultado.IdUsuario,
                Activo: resultado.Activo,
                FechaModificacion: resultado.FechaModificacion,
                Mensaje: "Zonificación de venta actualizada exitosamente",
                IdPerfil: resultado.IdPerfil,
                CodigoPerfil: resultado.CodigoPerfil,
                FechaInicioCambio: resultado.FechaInicioCambio,
                FechaFinCambio: resultado.FechaFinCambio,
                ReemplazoPorCambioEsquema: false);

            return Resultado<ActualizarZonificacionVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar zonificación de venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdZonificacionVenta", idZonificacionVenta.ToString() },
                    { "Mensaje", ex.Message }
                });
            return Resultado<ActualizarZonificacionVentaResponse>.Fallo($"Error al actualizar zonificación: {ex.Message}");
        }
    }
}
