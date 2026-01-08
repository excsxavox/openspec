using Microsoft.Extensions.Logging;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente para consumir el microservicio de Catálogos
/// </summary>
public class CatalogosApiCliente : ICatalogosApiCliente
{
    private readonly ILogger<CatalogosApiCliente> _logger;

    // Datos simulados para desarrollo
    private static readonly List<CatalogoMaestroResponse> _catalogosMaestros = new()
    {
        new CatalogoMaestroResponse
        {
            IdCatalogoMaestro = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdEmpresa = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "TIPO_DOCUMENTO",
            Valor = "Tipos de Documento",
            OrdenNivel = 1,
            EstaActivo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow
        },
        new CatalogoMaestroResponse
        {
            IdCatalogoMaestro = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            IdEmpresa = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Codigo = "ESTADO_CIVIL",
            Valor = "Estados Civiles",
            OrdenNivel = 2,
            EstaActivo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow
        }
    };

    private static readonly List<CatalogoDetalleResponse> _catalogosDetalles = new()
    {
        new CatalogoDetalleResponse
        {
            IdCatalogoDetalle = Guid.NewGuid(),
            IdCatalogoMaestro = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdEmpresa = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Nivel = 1,
            CodigoDetalle = "CED",
            Valor = "Cédula",
            OrdenNivel = 1,
            OrdenRelacion = 1,
            EstaActivo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow,
            CodigoMaestro = "TIPO_DOCUMENTO"
        },
        new CatalogoDetalleResponse
        {
            IdCatalogoDetalle = Guid.NewGuid(),
            IdCatalogoMaestro = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdEmpresa = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Nivel = 1,
            CodigoDetalle = "RUC",
            Valor = "RUC",
            OrdenNivel = 2,
            OrdenRelacion = 2,
            EstaActivo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow,
            CodigoMaestro = "TIPO_DOCUMENTO"
        },
        new CatalogoDetalleResponse
        {
            IdCatalogoDetalle = Guid.NewGuid(),
            IdCatalogoMaestro = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            IdEmpresa = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Nivel = 1,
            CodigoDetalle = "PAS",
            Valor = "Pasaporte",
            OrdenNivel = 3,
            OrdenRelacion = 3,
            EstaActivo = true,
            FechaCreacion = DateTime.UtcNow.AddMonths(-6),
            FechaActualizacion = DateTime.UtcNow,
            CodigoMaestro = "TIPO_DOCUMENTO"
        }
    };

    public CatalogosApiCliente(ILogger<CatalogosApiCliente> logger)
    {
        _logger = logger;
    }

    public Task<List<CatalogoMaestroResponse>> ObtenerCatalogosMaestrosAsync(Guid idEmpresa)
    {
        _logger.LogInformation("Obteniendo catálogos maestros para empresa: {IdEmpresa}", idEmpresa);
        
        var catalogos = _catalogosMaestros
            .Where(c => c.IdEmpresa == idEmpresa || c.IdEmpresa == null)
            .ToList();
            
        return Task.FromResult(catalogos);
    }

    public Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(string codigo)
    {
        _logger.LogInformation("Obteniendo catálogo completo: {Codigo}", codigo);
        
        var maestro = _catalogosMaestros.FirstOrDefault(c => c.Codigo == codigo);
        
        if (maestro == null)
        {
            return Task.FromResult<CatalogoCompletoResponse?>(null);
        }
        
        var detalles = _catalogosDetalles
            .Where(d => d.IdCatalogoMaestro == maestro.IdCatalogoMaestro)
            .ToList();
            
        var resultado = new CatalogoCompletoResponse
        {
            Maestro = maestro,
            Detalles = detalles,
            TotalDetalles = detalles.Count
        };
        
        return Task.FromResult<CatalogoCompletoResponse?>(resultado);
    }

    public Task<List<CatalogoDetalleResponse>> ObtenerDetallesPorMaestroAsync(Guid idCatalogoMaestro)
    {
        _logger.LogInformation("Obteniendo detalles para catálogo maestro: {IdMaestro}", idCatalogoMaestro);
        
        var detalles = _catalogosDetalles
            .Where(d => d.IdCatalogoMaestro == idCatalogoMaestro)
            .ToList();
            
        return Task.FromResult(detalles);
    }
}

