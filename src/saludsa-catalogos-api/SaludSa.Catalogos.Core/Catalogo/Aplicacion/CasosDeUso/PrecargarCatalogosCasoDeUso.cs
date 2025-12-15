using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para precargar todos los catálogos de Affinity en Redis
/// </summary>
public class PrecargarCatalogosCasoDeUso
{
    private readonly IAffinityClientePort _affinityCliente;
    private readonly ICachePort _cache;
    private readonly ILogger<PrecargarCatalogosCasoDeUso> _logger;
    private readonly CacheOptions _cacheOptions;

    public PrecargarCatalogosCasoDeUso(
        IAffinityClientePort affinityCliente,
        ICachePort cache,
        ILogger<PrecargarCatalogosCasoDeUso> logger,
        IOptions<CacheOptions> cacheOptions)
    {
        _affinityCliente = affinityCliente;
        _cache = cache;
        _logger = logger;
        _cacheOptions = cacheOptions.Value;
    }

    public async Task<PrecargarCatalogosDto> EjecutarAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando precarga COMPLETA de catálogos de Affinity");
        _logger.LogInformation("Configuración de caché - Catálogos: {CatalogosHoras}h, Planes: {PlanesHoras}h", 
            _cacheOptions.ExpiracionCatalogosHoras, 
            _cacheOptions.ExpiracionPlanesHoras);

        var catalogosActualizados = new List<string>();

        // 1. Autenticar (si falla, lanza excepción para manejo en controlador)
        _logger.LogInformation("Autenticando en Affinity...");
        await _affinityCliente.AutenticarAsync(cancellationToken);
        _logger.LogInformation("Autenticación exitosa");

        // 2. Precargar catálogos básicos (configurado desde appsettings)
        var expiracionCatalogos = _cacheOptions.ExpiracionCatalogos;

        await PrecargarCatalogoAsync("provincias", async () =>
        {
            var datos = await _affinityCliente.ObtenerProvinciasAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:provincias", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("generos", async () =>
        {
            var datos = await _affinityCliente.ObtenerGenerosAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:generos", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("tiposIdentificacion", async () =>
        {
            var datos = await _affinityCliente.ObtenerTiposIdentificacionAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:tiposIdentificacion", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("estructurasPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerEstructurasPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:estructurasPyme", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("partesPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerPartesPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:partesPyme", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("materialesPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerMaterialesPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:materialesPyme", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("aceptacionesPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerAceptacionesPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:aceptacionesPyme", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("tiposCuenta", async () =>
        {
            var datos = await _affinityCliente.ObtenerTiposCuentaAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:tiposCuenta", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("periodicidadesPago", async () =>
        {
            var datos = await _affinityCliente.ObtenerPeriodicidadesPagoAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:periodicidadesPago", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        await PrecargarCatalogoAsync("empresas", async () =>
        {
            var datos = await _affinityCliente.ObtenerEmpresasAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:empresas", datos, expiracionCatalogos, cancellationToken);
        }, catalogosActualizados);

        // 3. Precargar ciudades para TODAS las provincias
        try
        {
            var provincias = await _cache.ObtenerAsync<List<Dominio.Entidades.Provincia>>(
                "affinity:catalogos:provincias", cancellationToken);

            if (provincias != null && provincias.Any())
            {
                _logger.LogInformation("Precargando ciudades para {Cantidad} provincias", provincias.Count);
                foreach (var provincia in provincias)
                {
                    await PrecargarCatalogoAsync($"ciudades:provincia:{provincia.Id}", async () =>
                    {
                        var ciudades = await _affinityCliente.ObtenerCiudadesAsync(provincia.Id, cancellationToken);
                        await _cache.GuardarAsync($"affinity:catalogos:ciudades:{provincia.Id}", ciudades, expiracionCatalogos, cancellationToken);
                    }, catalogosActualizados);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar ciudades por provincia");
        }

        // 4. Precargar planes para TODOS los sponsors activos
        try
        {
            var empresas = await _cache.ObtenerAsync<List<Dominio.Entidades.Empresa>>(
                "affinity:catalogos:empresas", cancellationToken);

            if (empresas != null && empresas.Any())
            {
                var sponsors = empresas
                    .Where(e => e.ClassificationId == 4 && e.Status == "ACTIVO")
                    .ToList();

                _logger.LogInformation("Precargando planes para {Cantidad} sponsors activos", sponsors.Count);

                var expiracionPlanes = _cacheOptions.ExpiracionPlanes;
                foreach (var sponsor in sponsors)
                {
                    await PrecargarCatalogoAsync($"planes:sponsor:{sponsor.CompanyId}", async () =>
                    {
                        var planes = await _affinityCliente.ObtenerPlanesProductoAsync(sponsor.CompanyId, cancellationToken);
                        await _cache.GuardarAsync($"affinity:catalogos:planes:{sponsor.CompanyId}", planes, expiracionPlanes, cancellationToken);
                    }, catalogosActualizados);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar planes por sponsor");
        }

        // 5. Precargar zonificación para TODAS las empresas activas
        try
        {
            var empresas = await _cache.ObtenerAsync<List<Dominio.Entidades.Empresa>>(
                "affinity:catalogos:empresas", cancellationToken);

            if (empresas != null && empresas.Any())
            {
                var empresasActivas = empresas
                    .Where(e => e.Status == "ACTIVO")
                    .ToList();

                _logger.LogInformation("Precargando zonificación para {Cantidad} empresas activas", empresasActivas.Count);

                foreach (var empresa in empresasActivas)
                {
                    await PrecargarCatalogoAsync($"zonificacion:empresa:{empresa.CompanyId}", async () =>
                    {
                        var zonas = await _affinityCliente.ObtenerZonificacionAsync(empresa.CompanyId, cancellationToken);
                        await _cache.GuardarAsync($"affinity:catalogos:zonificacion:{empresa.CompanyId}", zonas, expiracionCatalogos, cancellationToken);
                    }, catalogosActualizados);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar zonificación por empresa");
        }

        _logger.LogInformation("Precarga finalizada. Catálogos actualizados: {Cantidad}",
            catalogosActualizados.Count);

        return new PrecargarCatalogosDto(
            CatalogosActualizados: catalogosActualizados.Count,
            Catalogos: catalogosActualizados,
            FechaPrecarga: DateTime.UtcNow
        );
    }

    private async Task PrecargarCatalogoAsync(
        string nombreCatalogo,
        Func<Task> accion,
        List<string> catalogosActualizados)
    {
        try
        {
            _logger.LogInformation("Precargando catálogo: {Catalogo}", nombreCatalogo);
            await accion();
            catalogosActualizados.Add(nombreCatalogo);
            _logger.LogInformation("Catálogo precargado exitosamente: {Catalogo}", nombreCatalogo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar catálogo: {Catalogo}", nombreCatalogo);
            // Los errores se loguean pero no detienen la precarga
        }
    }
}


