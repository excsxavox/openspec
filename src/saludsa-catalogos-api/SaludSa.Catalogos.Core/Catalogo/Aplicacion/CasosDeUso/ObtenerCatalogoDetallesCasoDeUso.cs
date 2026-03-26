using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un catálogo con todos sus detalles por código
/// </summary>
public class ObtenerCatalogoDetallesCasoDeUso : IObtenerCatalogoDetallesCasoDeUso
{
    private readonly ICatalogoRepositorio _catalogoRepository;
    private readonly ICatalogoDetalleRepositorio _detalleRepository;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerCatalogoDetallesCasoDeUso(
        ICatalogoRepositorio catalogoRepository,
        ICatalogoDetalleRepositorio detalleRepository,
        ILoggerPort loggerEventGrid)
    {
        _catalogoRepository = catalogoRepository;
        _detalleRepository = detalleRepository;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<CatalogoCompletoDto>> EjecutarAsync(
        string codigo, 
        Guid? idCompania, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener el catálogo
            var catalogo = await _catalogoRepository.ObtenerPorCodigoAsync(codigo, idCompania, cancellationToken);

            if (catalogo == null)
            {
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
                CodigoCatalogo = catalogo.Codigo,
                CodigoAffinity = d.CodigoAffinity,
                JsonAffinity = d.JsonAffinity
            }).ToList();

            var catalogoCompleto = new CatalogoCompletoDto
            {
                Catalogo = catalogoDto,
                Detalles = detallesDto,
                TotalDetalles = detallesDto.Count
            };

            _loggerEventGrid.Info(
                "Catálogo completo obtenido",
                new Dictionary<string, string>
                {
                    { "Codigo", codigo },
                    { "Total", catalogoCompleto.TotalDetalles.ToString() }
                });

            return Resultado<CatalogoCompletoDto>.Exito(catalogoCompleto);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener catálogo completo",
                ex,
                new Dictionary<string, string> { { "Codigo", codigo } });
            return Resultado<CatalogoCompletoDto>.Fallo($"Error al obtener el catálogo completo: {ex.Message}");
        }
    }
}
