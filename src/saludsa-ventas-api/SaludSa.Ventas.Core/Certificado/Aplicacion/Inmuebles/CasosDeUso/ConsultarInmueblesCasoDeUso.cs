using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;

/// <summary>
/// Caso de uso para consultar inmuebles con filtros y paginación opcional
/// </summary>
public class ConsultarInmueblesCasoDeUso
{
    private readonly IInmuebleRepositorio _repositorio;
    private readonly ILogger<ConsultarInmueblesCasoDeUso> _logger;

    public ConsultarInmueblesCasoDeUso(
        IInmuebleRepositorio repositorio,
        ILogger<ConsultarInmueblesCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la consulta de inmuebles. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<InmuebleDto>> EjecutarAsync(
        ConsultarInmueblesRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Convertir request a filtros del repositorio
            var filtros = new ConsultarInmueblesFiltros(
                IdVentas: request.IdVentas,
                IdCatTipoBien: request.IdCatTipoBien,
                IdCatProvincia: request.IdCatProvincia,
                IdCatCiudad: request.IdCatCiudad,
                Sector: request.Sector,
                CumpleValidaciones: request.CumpleValidaciones);

            RespuestaConsultaRepositorio<InmuebleDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (inmuebles, totalRegistros) = await _repositorio.ConsultarAsync(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var inmueblesDto = inmuebles.Select(i => MapearADto(i)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<InmuebleDto>.ConPaginacion(
                    datos: inmueblesDto,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var inmuebles = await _repositorio.ConsultarTodosAsync(
                    filtros,
                    cancellationToken);

                var inmueblesDto = inmuebles.Select(i => MapearADto(i)).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<InmuebleDto>.SinPaginacion(inmueblesDto);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar inmuebles: {Mensaje}", ex.Message);
            throw;
        }
    }

    private static InmuebleDto MapearADto(Inmueble inmueble)
    {
        return new InmuebleDto(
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
            AnioConstruccion: inmueble.AnioConstruccion,
            NumeroPisos: inmueble.NumeroPisos,
            DistanciaMarMetros: inmueble.DistanciaMarMetros,
            EsRegionInsular: inmueble.EsRegionInsular,
            EsZonaUrbana: inmueble.EsZonaUrbana,
            CumpleValidaciones: inmueble.CumpleValidaciones,
            Observaciones: inmueble.Observaciones,
            Activo: inmueble.Activo,
            FechaCreacion: inmueble.FechaCreacion,
            FechaModificacion: inmueble.FechaModificacion,
            FechaEliminacion: inmueble.FechaEliminacion,
            UsuarioCreacion: inmueble.UsuarioCreacion,
            UsuarioModificacion: inmueble.UsuarioModificacion,
            UsuarioEliminacion: inmueble.UsuarioEliminacion);
    }
}
