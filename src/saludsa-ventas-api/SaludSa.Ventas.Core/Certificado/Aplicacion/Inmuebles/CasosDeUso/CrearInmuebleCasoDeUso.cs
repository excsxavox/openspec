using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo inmueble
/// </summary>
public class CrearInmuebleCasoDeUso
{
    private readonly IInmuebleRepositorio _repositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ILogger<CrearInmuebleCasoDeUso> _logger;

    public CrearInmuebleCasoDeUso(
        IInmuebleRepositorio repositorio,
        IVentaRepositorio ventaRepositorio,
        ILogger<CrearInmuebleCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación de un nuevo inmueble
    /// </summary>
    public async Task<Resultado<CrearInmuebleResponse>> EjecutarAsync(
        CrearInmuebleRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones de negocio
            if (string.IsNullOrWhiteSpace(request.CallePrincipal))
            {
                return Resultado<CrearInmuebleResponse>.Fallo(
                    "La calle principal es requerida");
            }

            if (string.IsNullOrWhiteSpace(request.NumeroCasa))
            {
                return Resultado<CrearInmuebleResponse>.Fallo(
                    "El número de casa es requerido");
            }

            // Validar que la venta exista
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(
                request.IdVentas,
                cancellationToken);

            if (venta == null)
            {
                return Resultado<CrearInmuebleResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            if (!venta.Activo)
            {
                return Resultado<CrearInmuebleResponse>.Fallo(
                    "La venta está inactiva");
            }

            // Validar que no exista otro inmueble activo para esta venta
            var inmuebleExistente = await _repositorio.ObtenerPorIdVentasAsync(
                request.IdVentas,
                cancellationToken);

            if (inmuebleExistente != null && inmuebleExistente.Activo)
            {
                return Resultado<CrearInmuebleResponse>.Fallo(
                    $"Ya existe un inmueble activo para la venta con ID {request.IdVentas}");
            }

            // Crear entidad
            var inmueble = new Inmueble
            {
                IdInmuebles = Guid.NewGuid(),
                IdVentas = request.IdVentas,
                IdCatTipoBien = request.IdCatTipoBien,
                IdCatProvincia = request.IdCatProvincia,
                IdCatCiudad = request.IdCatCiudad,
                CallePrincipal = request.CallePrincipal,
                CalleSecundaria = request.CalleSecundaria,
                Sector = request.Sector,
                NombreConjunto = request.NombreConjunto,
                NumeroManzana = request.NumeroManzana,
                NumeroCasa = request.NumeroCasa,
                AnioConstruccion = request.AnioConstruccion,
                NumeroPisos = request.NumeroPisos,
                DistanciaMarMetros = request.DistanciaMarMetros,
                EsRegionInsular = request.EsRegionInsular,
                EsZonaUrbana = request.EsZonaUrbana,
                CumpleValidaciones = request.CumpleValidaciones,
                Observaciones = request.Observaciones,
                DetalleEstructura = DetalleEstructuraHelper.Serializar(request.DetalleEstructura),
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            // Guardar en repositorio
            var inmuebleGuardado = await _repositorio.CrearAsync(inmueble, cancellationToken);

            // Mapear a DTO
            var response = new CrearInmuebleResponse(
                IdInmuebles: inmuebleGuardado.IdInmuebles,
                IdVentas: inmuebleGuardado.IdVentas,
                FechaCreacion: inmuebleGuardado.FechaCreacion            );

            return Resultado<CrearInmuebleResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear inmueble: {Mensaje}", ex.Message);
            }
            return Resultado<CrearInmuebleResponse>.Fallo(
                $"Error al crear inmueble: {ex.Message}");
        }
    }
}
