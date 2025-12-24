using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo maestro con todos sus detalles por código
/// </summary>
public class ObtenerCatalogoDetallesCasoDeUso : IObtenerCatalogoDetallesCasoDeUso
{
    private readonly ICatalogoMaestroRepositorio _maestroRepository;
    private readonly ICatalogoDetalleRepositorio _detalleRepository;
    private readonly ILogger<ObtenerCatalogoDetallesCasoDeUso> _logger;

    public ObtenerCatalogoDetallesCasoDeUso(
        ICatalogoMaestroRepositorio maestroRepository,
        ICatalogoDetalleRepositorio detalleRepository,
        ILogger<ObtenerCatalogoDetallesCasoDeUso> logger)
    {
        _maestroRepository = maestroRepository;
        _detalleRepository = detalleRepository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoCompletoDto>> EjecutarAsync(
        string codigo, 
        Guid? idEmpresa, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo catálogo completo con código: {Codigo} para empresa: {IdEmpresa}", codigo, idEmpresa?.ToString() ?? "NULL");

            // Obtener el catálogo maestro
            var maestro = await _maestroRepository.ObtenerPorCodigoAsync(codigo, idEmpresa, cancellationToken);

            if (maestro == null)
            {
                _logger.LogWarning("Catálogo maestro con código {Codigo} no encontrado para empresa {IdEmpresa}", codigo, idEmpresa?.ToString() ?? "NULL");
                return Resultado<CatalogoCompletoDto>.Fallo($"Catálogo maestro con código '{codigo}' no encontrado");
            }

            // Obtener los detalles del catálogo
            var detalles = await _detalleRepository.ObtenerActivosPorMaestroAsync(maestro.IdCatalogoMaestro, cancellationToken);

            // Mapear a DTOs
            var maestroDto = new CatalogoMaestroDto
            {
                IdCatalogoMaestro = maestro.IdCatalogoMaestro,
                IdEmpresa = maestro.IdEmpresa,
                Codigo = maestro.Codigo,
                Valor = maestro.Valor,
                OrdenNivel = maestro.OrdenNivel,
                EstaActivo = maestro.EstaActivo,
                FechaCreacion = maestro.FechaCreacion,
                FechaActualizacion = maestro.FechaActualizacion
            };

            var detallesDto = detalles.Select(d => new CatalogoDetalleDto
            {
                IdCatalogoDetalle = d.IdCatalogoDetalle,
                IdCatalogoMaestro = d.IdCatalogoMaestro,
                IdEmpresa = d.IdEmpresa,
                Nivel = d.Nivel,
                CodigoDetalle = d.CodigoDetalle,
                Valor = d.Valor,
                OrdenNivel = d.OrdenNivel,
                OrdenRelacion = d.OrdenRelacion,
                EstaActivo = d.EstaActivo,
                FechaCreacion = d.FechaCreacion,
                FechaActualizacion = d.FechaActualizacion,
                CodigoMaestro = maestro.Codigo
            }).ToList();

            var catalogoCompleto = new CatalogoCompletoDto
            {
                Maestro = maestroDto,
                Detalles = detallesDto,
                TotalDetalles = detallesDto.Count
            };

            _logger.LogInformation("Catálogo completo obtenido: {Codigo} con {Total} detalles", codigo, catalogoCompleto.TotalDetalles);

            return Resultado<CatalogoCompletoDto>.Exito(catalogoCompleto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo completo con código: {Codigo}", codigo);
            return Resultado<CatalogoCompletoDto>.Fallo($"Error al obtener el catálogo completo: {ex.Message}");
        }
    }
}

