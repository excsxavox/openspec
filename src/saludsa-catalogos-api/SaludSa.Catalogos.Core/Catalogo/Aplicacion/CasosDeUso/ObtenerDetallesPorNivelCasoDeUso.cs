using AutoMapper;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener detalles por nivel de un catálogo maestro
/// </summary>
public class ObtenerDetallesPorNivelCasoDeUso : IObtenerDetallesPorNivelCasoDeUso
{
    private readonly ICatalogoDetalleRepositorio _repositorio;
    private readonly IMapper _mapper;
    private readonly ILogger<ObtenerDetallesPorNivelCasoDeUso> _logger;

    public ObtenerDetallesPorNivelCasoDeUso(
        ICatalogoDetalleRepositorio repositorio,
        IMapper mapper,
        ILogger<ObtenerDetallesPorNivelCasoDeUso> logger)
    {
        _repositorio = repositorio;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Resultado<List<CatalogoDetalleDto>>> EjecutarAsync(
        Guid idCatalogoMaestro,
        int nivel,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Obteniendo detalles nivel {Nivel} para catálogo maestro: {IdMaestro}",
                nivel, idCatalogoMaestro);

            var detalles = await _repositorio.ObtenerPorNivelAsync(idCatalogoMaestro, nivel, cancellationToken);
            var detallesDto = _mapper.Map<List<CatalogoDetalleDto>>(detalles);

            _logger.LogInformation(
                "Se encontraron {Cantidad} detalles para nivel {Nivel}",
                detallesDto.Count, nivel);

            return Resultado<List<CatalogoDetalleDto>>.Exito(detallesDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error al obtener detalles nivel {Nivel} del catálogo maestro {IdMaestro}",
                nivel, idCatalogoMaestro);
            return Resultado<List<CatalogoDetalleDto>>.Fallo($"Error al obtener los detalles: {ex.Message}");
        }
    }
}

