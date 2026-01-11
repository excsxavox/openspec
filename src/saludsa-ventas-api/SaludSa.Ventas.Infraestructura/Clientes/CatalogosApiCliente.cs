using Microsoft.Extensions.Logging;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente para consumir el microservicio de Catálogos
/// </summary>
public class CatalogosApiCliente : ICatalogosApiCliente
{
    private readonly ILogger<CatalogosApiCliente> _logger;

    // Datos simulados para desarrollo
    private static readonly List<CatalogoResponse> _catalogos = new()
    {
        new CatalogoResponse
        {
            IdCatalogos = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdCompania = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "TIPO_DOCUMENTO",
            Valor = "Tipos de Documento",
            Orden = 1,
            Activo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow
        },
        new CatalogoResponse
        {
            IdCatalogos = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            IdCompania = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "ESTADO_CIVIL",
            Valor = "Estados Civiles",
            Orden = 2,
            Activo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow
        }
    };

    private static readonly List<CatalogoDetalleResponse> _catalogosDetalles = new()
    {
        new CatalogoDetalleResponse
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            IdCatalogos = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdCompania = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "CED",
            Valor = "Cédula",
            Orden = 1,
            Activo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaModificacion = DateTime.UtcNow,
            CodigoCatalogo = "TIPO_DOCUMENTO"
        },
        new CatalogoDetalleResponse
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            IdCatalogos = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdCompania = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "RUC",
            Valor = "RUC",
            Orden = 2,
            Activo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaModificacion = DateTime.UtcNow,
            CodigoCatalogo = "TIPO_DOCUMENTO"
        },
        new CatalogoDetalleResponse
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            IdCatalogos = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdCompania = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "PAS",
            Valor = "Pasaporte",
            Orden = 3,
            Activo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaModificacion = DateTime.UtcNow,
            CodigoCatalogo = "TIPO_DOCUMENTO"
        }
    };

    public CatalogosApiCliente(ILogger<CatalogosApiCliente> logger)
    {
        _logger = logger;
    }

    public Task<List<CatalogoResponse>> ObtenerCatalogosAsync(Guid idCompania)
    {
        _logger.LogInformation("Obteniendo catálogos para compañía: {IdCompania}", idCompania);
        
        var catalogos = _catalogos
            .Where(c => c.IdCompania == idCompania || c.IdCompania == null)
            .ToList();
            
        return Task.FromResult(catalogos);
    }

    public Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(string codigo)
    {
        _logger.LogInformation("Obteniendo catálogo completo: {Codigo}", codigo);
        
        var catalogo = _catalogos.FirstOrDefault(c => c.Codigo == codigo);
        
        if (catalogo == null)
        {
            return Task.FromResult<CatalogoCompletoResponse?>(null);
        }
        
        var detalles = _catalogosDetalles
            .Where(d => d.IdCatalogos == catalogo.IdCatalogos)
            .ToList();
            
        var resultado = new CatalogoCompletoResponse
        {
            Catalogo = catalogo,
            Detalles = detalles,
            TotalDetalles = detalles.Count
        };
        
        return Task.FromResult<CatalogoCompletoResponse?>(resultado);
    }

    public Task<List<CatalogoDetalleResponse>> ObtenerDetallesPorCatalogoAsync(Guid idCatalogos)
    {
        _logger.LogInformation("Obteniendo detalles para catálogo: {IdCatalogos}", idCatalogos);
        
        var detalles = _catalogosDetalles
            .Where(d => d.IdCatalogos == idCatalogos)
            .ToList();
            
        return Task.FromResult(detalles);
    }
}
