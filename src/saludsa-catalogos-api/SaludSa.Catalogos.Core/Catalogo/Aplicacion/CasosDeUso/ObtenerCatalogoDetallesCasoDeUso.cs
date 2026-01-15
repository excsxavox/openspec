using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo con todos sus detalles por código
/// </summary>
public class ObtenerCatalogoDetallesCasoDeUso : IObtenerCatalogoDetallesCasoDeUso
{
    private readonly ICatalogoRepositorio _catalogoRepository;
    private readonly ICatalogoDetalleRepositorio _detalleRepository;
    private readonly ILogger<ObtenerCatalogoDetallesCasoDeUso> _logger;

    public ObtenerCatalogoDetallesCasoDeUso(
        ICatalogoRepositorio catalogoRepository,
        ICatalogoDetalleRepositorio detalleRepository,
        ILogger<ObtenerCatalogoDetallesCasoDeUso> logger)
    {
        _catalogoRepository = catalogoRepository;
        _detalleRepository = detalleRepository;
        _logger = logger;
    }

    public async Task<Resultado<CatalogoCompletoDto>> EjecutarAsync(
        string codigo, 
        Guid? idCompania, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Obteniendo catálogo completo con código: {Codigo} para compañía: {IdCompania}", codigo, idCompania?.ToString() ?? "null");
            }

            // Obtener el catálogo
            var catalogo = await _catalogoRepository.ObtenerPorCodigoAsync(codigo, idCompania, cancellationToken);

            if (catalogo == null)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Catálogo con código {Codigo} no encontrado para compañía {IdCompania}", codigo, idCompania?.ToString() ?? "null");
                }
                return Resultado<CatalogoCompletoDto>.Fallo($"Catálogo con código '{codigo}' no encontrado");
            }

            // Obtener los detalles del catálogo
            var detalles = await _detalleRepository.ObtenerActivosPorCatalogoAsync(catalogo.IdCatalogos, cancellationToken);

            // Mapear a DTOs
            var catalogoDto = new CatalogoDto
            {
                IdCatalogos = catalogo.IdCatalogos,
                IdCompania = catalogo.IdCompania,
                Codigo = catalogo.Codigo,
                Valor = catalogo.Valor,
                Activo = catalogo.Activo,
                FechaCreacion = catalogo.FechaCreacion,
                FechaModificacion = catalogo.FechaModificacion,
                FechaEliminacion = catalogo.FechaEliminacion,
                UsuarioCreacion = catalogo.UsuarioCreacion,
                UsuarioModificacion = catalogo.UsuarioModificacion,
                UsuarioEliminacion = catalogo.UsuarioEliminacion
            };

            var detallesDto = detalles.Select(d => new CatalogoDetalleDto
            {
                IdCatalogoDetalles = d.IdCatalogoDetalles,
                IdCatalogos = d.IdCatalogos,
                IdCatalogoDetallePadre = d.IdCatalogoDetallePadre,
                Codigo = d.Codigo,
                Valor = d.Valor,
                Orden = d.Orden,
                Activo = d.Activo,
                FechaCreacion = d.FechaCreacion,
                FechaModificacion = d.FechaModificacion,
                FechaEliminacion = d.FechaEliminacion,
                UsuarioCreacion = d.UsuarioCreacion,
                UsuarioModificacion = d.UsuarioModificacion,
                UsuarioEliminacion = d.UsuarioEliminacion,
                CodigoCatalogo = catalogo.Codigo
            }).ToList();

            var catalogoCompleto = new CatalogoCompletoDto
            {
                Catalogo = catalogoDto,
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
