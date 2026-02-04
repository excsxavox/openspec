using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un inmueble existente
/// </summary>
public class ActualizarInmuebleCasoDeUso
{
    private readonly IInmuebleRepositorio _repositorio;
    private readonly ILogger<ActualizarInmuebleCasoDeUso> _logger;

    public ActualizarInmuebleCasoDeUso(
        IInmuebleRepositorio repositorio,
        ILogger<ActualizarInmuebleCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la actualización de un inmueble
    /// </summary>
    public async Task<Resultado<ActualizarInmuebleResponse>> EjecutarAsync(
        ActualizarInmuebleRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones
            if (string.IsNullOrWhiteSpace(request.CallePrincipal))
            {
                return Resultado<ActualizarInmuebleResponse>.Fallo(
                    "La calle principal es requerida");
            }

            if (string.IsNullOrWhiteSpace(request.NumeroCasa))
            {
                return Resultado<ActualizarInmuebleResponse>.Fallo(
                    "El número de casa es requerido");
            }

            // Validar existencia primero (sin tracking)
            var inmuebleExistente = await _repositorio.ObtenerPorIdAsync(
                request.IdInmuebles,
                cancellationToken);

            if (inmuebleExistente == null)
            {
                return Resultado<ActualizarInmuebleResponse>.Fallo(
                    $"No se encontró el inmueble con ID {request.IdInmuebles}");
            }

            // Obtener con tracking para actualizar
            var inmuebleParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
                request.IdInmuebles,
                cancellationToken);

            if (inmuebleParaActualizar == null)
            {
                return Resultado<ActualizarInmuebleResponse>.Fallo(
                    $"No se encontró el inmueble con ID {request.IdInmuebles}");
            }

            // Actualizar propiedades
            inmuebleParaActualizar.IdVentas = request.IdVentas;
            inmuebleParaActualizar.IdCatTipoBien = request.IdCatTipoBien;
            inmuebleParaActualizar.IdCatProvincia = request.IdCatProvincia;
            inmuebleParaActualizar.IdCatCiudad = request.IdCatCiudad;
            inmuebleParaActualizar.CallePrincipal = request.CallePrincipal;
            inmuebleParaActualizar.CalleSecundaria = request.CalleSecundaria;
            inmuebleParaActualizar.Sector = request.Sector;
            inmuebleParaActualizar.NombreConjunto = request.NombreConjunto;
            inmuebleParaActualizar.NumeroManzana = request.NumeroManzana;
            inmuebleParaActualizar.NumeroCasa = request.NumeroCasa;
            inmuebleParaActualizar.AnioConstruccion = request.AnioConstruccion;
            inmuebleParaActualizar.NumeroPisos = request.NumeroPisos;
            inmuebleParaActualizar.DistanciaMarMetros = request.DistanciaMarMetros;
            inmuebleParaActualizar.EsRegionInsular = request.EsRegionInsular;
            inmuebleParaActualizar.EsZonaUrbana = request.EsZonaUrbana;
            inmuebleParaActualizar.CumpleValidaciones = request.CumpleValidaciones;
            inmuebleParaActualizar.Observaciones = request.Observaciones;
            inmuebleParaActualizar.DetalleEstructura = DetalleEstructuraHelper.Serializar(request.DetalleEstructura);
            inmuebleParaActualizar.FechaModificacion = DateTime.UtcNow;
            inmuebleParaActualizar.UsuarioModificacion = usuarioAuditoria;

            // Guardar cambios
            var inmuebleActualizado = await _repositorio.ActualizarAsync(inmuebleParaActualizar, cancellationToken);

            // Mapear a DTO
            var response = new ActualizarInmuebleResponse(
                IdInmuebles: inmuebleActualizado.IdInmuebles,
                FechaModificacion: DateTime.UtcNow); // Usar el mismo valor establecido en la línea 89

            return Resultado<ActualizarInmuebleResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar inmueble: {Mensaje}", ex.Message);
            }
            return Resultado<ActualizarInmuebleResponse>.Fallo(
                $"Error al actualizar inmueble: {ex.Message}");
        }
    }
}
