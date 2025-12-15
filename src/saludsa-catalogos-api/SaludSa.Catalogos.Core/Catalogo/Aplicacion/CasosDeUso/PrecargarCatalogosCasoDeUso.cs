using Microsoft.Extensions.Logging;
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

    public PrecargarCatalogosCasoDeUso(
        IAffinityClientePort affinityCliente,
        ICachePort cache,
        ILogger<PrecargarCatalogosCasoDeUso> logger)
    {
        _affinityCliente = affinityCliente;
        _cache = cache;
        _logger = logger;
    }

    public async Task<PrecargarCatalogosRespuesta> EjecutarAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando precarga COMPLETA de catálogos de Affinity");

        var catalogosActualizados = new List<string>();
        var errores = new List<string>();

        // 1. Autenticar
        try
        {
            _logger.LogInformation("Autenticando en Affinity...");
            await _affinityCliente.AutenticarAsync(cancellationToken);
            _logger.LogInformation("Autenticación exitosa");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al autenticar en Affinity");
            errores.Add($"Autenticación: {ex.Message}");
            return new PrecargarCatalogosRespuesta(false, 0, catalogosActualizados, errores, DateTime.UtcNow);
        }

        // 2. Precargar catálogos básicos (24 horas de expiración)
        var expiracion24h = TimeSpan.FromHours(24);

        await PrecargarCatalogoAsync("provincias", async () =>
        {
            var datos = await _affinityCliente.ObtenerProvinciasAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:provincias", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("generos", async () =>
        {
            var datos = await _affinityCliente.ObtenerGenerosAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:generos", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("tiposIdentificacion", async () =>
        {
            var datos = await _affinityCliente.ObtenerTiposIdentificacionAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:tiposIdentificacion", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("estructurasPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerEstructurasPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:estructurasPyme", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("partesPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerPartesPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:partesPyme", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("materialesPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerMaterialesPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:materialesPyme", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("aceptacionesPyme", async () =>
        {
            var datos = await _affinityCliente.ObtenerAceptacionesPymeAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:aceptacionesPyme", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("tiposCuenta", async () =>
        {
            var datos = await _affinityCliente.ObtenerTiposCuentaAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:tiposCuenta", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("periodicidadesPago", async () =>
        {
            var datos = await _affinityCliente.ObtenerPeriodicidadesPagoAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:periodicidadesPago", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

        await PrecargarCatalogoAsync("empresas", async () =>
        {
            var datos = await _affinityCliente.ObtenerEmpresasAsync(cancellationToken);
            await _cache.GuardarAsync("affinity:catalogos:empresas", datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);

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
                        await _cache.GuardarAsync($"affinity:catalogos:ciudades:{provincia.Id}", ciudades, expiracion24h, cancellationToken);
                    }, catalogosActualizados, errores);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar ciudades por provincia");
            errores.Add($"Ciudades: {ex.Message}");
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

                var expiracion1h = TimeSpan.FromHours(1);
                foreach (var sponsor in sponsors)
                {
                    await PrecargarCatalogoAsync($"planes:sponsor:{sponsor.CompanyId}", async () =>
                    {
                        var planes = await _affinityCliente.ObtenerPlanesProductoAsync(sponsor.CompanyId, cancellationToken);
                        await _cache.GuardarAsync($"affinity:catalogos:planes:{sponsor.CompanyId}", planes, expiracion1h, cancellationToken);
                    }, catalogosActualizados, errores);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar planes por sponsor");
            errores.Add($"Planes: {ex.Message}");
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
                        await _cache.GuardarAsync($"affinity:catalogos:zonificacion:{empresa.CompanyId}", zonas, expiracion24h, cancellationToken);
                    }, catalogosActualizados, errores);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al precargar zonificación por empresa");
            errores.Add($"Zonificación: {ex.Message}");
        }

        _logger.LogInformation("Precarga finalizada. Catálogos actualizados: {Cantidad}, Errores: {Errores}",
            catalogosActualizados.Count, errores.Count);

        return new PrecargarCatalogosRespuesta(
            Exitoso: errores.Count == 0,
            CatalogosActualizados: catalogosActualizados.Count,
            CatalogosActualizadosLista: catalogosActualizados,
            Errores: errores,
            FechaPrecarga: DateTime.UtcNow
        );
    }

    private async Task PrecargarCatalogoAsync(
        string nombreCatalogo,
        Func<Task> accion,
        List<string> catalogosActualizados,
        List<string> errores)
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
            errores.Add($"{nombreCatalogo}: {ex.Message}");
        }
    }
}


