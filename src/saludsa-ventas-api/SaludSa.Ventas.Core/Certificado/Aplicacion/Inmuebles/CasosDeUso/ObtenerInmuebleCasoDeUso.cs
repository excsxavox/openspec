using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un inmueble por ID
/// </summary>
public class ObtenerInmuebleCasoDeUso
{
    private readonly IInmuebleRepositorio _repositorio;
    private readonly ILogger<ObtenerInmuebleCasoDeUso> _logger;

    public ObtenerInmuebleCasoDeUso(
        IInmuebleRepositorio repositorio,
        ILogger<ObtenerInmuebleCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la obtención de un inmueble por ID
    /// </summary>
    public async Task<Resultado<ObtenerInmuebleResponse>> EjecutarAsync(
        ObtenerInmuebleRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var inmueble = await _repositorio.ObtenerPorIdAsync(
                request.IdInmuebles,
                cancellationToken);

            if (inmueble == null)
            {
                return Resultado<ObtenerInmuebleResponse>.Fallo(
                    $"No se encontró el inmueble con ID {request.IdInmuebles}");
            }

            var inmuebleDto = new InmuebleDto(
                IdInmuebles: inmueble.IdInmuebles,
                IdVentas: inmueble.IdVentas,
                IdCatTipoBien: inmueble.IdCatTipoBien,
                IdCatProvincia: inmueble.IdCatProvincia,
                IdCatCiudad: inmueble.IdCatCiudad,
                CallePrincipal: inmueble.CallePrincipal,
                CalleSecundaria: inmueble.CalleSecundaria,
                Sector: inmueble.Sector,
                NombreConjunto: inmueble.NombreConjunto,
                NumeroManzana: inmueble.NumeroManzana,
                NumeroCasa: inmueble.NumeroCasa,
                Numeracion: inmueble.Numeracion,
                AnioConstruccion: inmueble.AnioConstruccion,
                NumeroPisos: inmueble.NumeroPisos,
                DistanciaMarMetros: inmueble.DistanciaMarMetros,
                EsRegionInsular: inmueble.EsRegionInsular,
                EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            DetalleEstructura: inmueble.DetalleEstructura,
            Activo: inmueble.Activo,
                FechaCreacion: inmueble.FechaCreacion,
                FechaModificacion: inmueble.FechaModificacion,
                FechaEliminacion: inmueble.FechaEliminacion,
                UsuarioCreacion: inmueble.UsuarioCreacion,
                UsuarioModificacion: inmueble.UsuarioModificacion,
                UsuarioEliminacion: inmueble.UsuarioEliminacion);

            var response = new ObtenerInmuebleResponse(Inmueble: inmuebleDto);

            return Resultado<ObtenerInmuebleResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener inmueble: {Mensaje}", ex.Message);
            return Resultado<ObtenerInmuebleResponse>.Fallo(
                $"Error al obtener inmueble: {ex.Message}");
        }
    }
}
