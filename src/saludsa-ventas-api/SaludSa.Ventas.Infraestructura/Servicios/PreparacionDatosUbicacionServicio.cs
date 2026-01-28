using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para preparar datos de ubicación
/// </summary>
public class PreparacionDatosUbicacionServicio : IPreparacionDatosUbicacionServicio
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;

    public PreparacionDatosUbicacionServicio(
        ILoggerPort loggerEventGrid,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
    }

    public async Task<(string codigoProvincia, string codigoCiudad)> PrepararDatosUbicacionAsync(
        Guid? idProvincia,
        Guid? idCiudad,
        CancellationToken cancellationToken = default)
    {
        string codigoProvincia;
        
        // Si es un GUID, retornarlo como GUID para obtener directamente CodigoAffinity
        if (idProvincia.HasValue)
        {
            codigoProvincia = idProvincia.Value.ToString();
        }
        else
        {
            // Si no es GUID, retornar string vacío (se validará después)
            codigoProvincia = string.Empty;
        }
        
        string codigoCiudad;
        
        // Si es un GUID, retornarlo como GUID para obtener directamente CodigoAffinity
        if (idCiudad.HasValue)
        {
            codigoCiudad = idCiudad.Value.ToString();
        }
        else
        {
            // Si no es GUID, retornar string vacío (se validará después)
            codigoCiudad = string.Empty;
        }
        
        // Solo aplicar validaciones y fallbacks si no son GUIDs
        if (!idProvincia.HasValue && !idCiudad.HasValue)
        {
            AplicarValidacionesYFallbacksUbicacion(ref codigoProvincia, ref codigoCiudad);
        }
        
        return (codigoProvincia, codigoCiudad);
    }

    public async Task<(int provinciaIdAffinity, int ciudadIdAffinity)> ObtenerIdsAffinityDesdeInmuebleAsync(
        Guid? idProvincia,
        Guid? idCiudad,
        CancellationToken cancellationToken = default)
    {
        // Obtener ID de Affinity de provincia desde GUID
        int provinciaIdAffinity;
        if (idProvincia.HasValue)
        {
            var provinciaIdAffinityNullable = await _conversionCodigosAffinityServicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(
                idProvincia.Value, cancellationToken);
            
            if (!provinciaIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener ID de Affinity para la provincia del inmueble. " +
                    $"IdCatProvincia: {idProvincia.Value}. " +
                    $"Verifique que el catálogo 'PROVINCIAS' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }

            provinciaIdAffinity = provinciaIdAffinityNullable.Value;
        }
        else
        {
            throw new InvalidOperationException(
                $"El IdCatProvincia del inmueble no es un GUID válido: 'null'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }

        // Obtener ID de Affinity de ciudad desde GUID
        int ciudadIdAffinity;
        if (idCiudad.HasValue)
        {
            var ciudadIdAffinityNullable = await _conversionCodigosAffinityServicio.ObtenerIdAffinityCiudadDesdeGuidAsync(
                idCiudad.Value, cancellationToken);
            
            if (!ciudadIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener ID de Affinity para la ciudad del inmueble. " +
                    $"IdCatCiudad: {idCiudad.Value}. " +
                    $"Verifique que el catálogo 'CIUDADES' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }

            ciudadIdAffinity = ciudadIdAffinityNullable.Value;
        }
        else
        {
            throw new InvalidOperationException(
                $"El IdCatCiudad del inmueble no es un GUID válido: 'null'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }

        return (provinciaIdAffinity, ciudadIdAffinity);
    }

    private static void AplicarValidacionesYFallbacksUbicacion(ref string codigoProvincia, ref string codigoCiudad)
    {
        // Validación y fallback para Pichincha
        if (codigoProvincia == CodigosProvincia.Pic && 
            (string.IsNullOrWhiteSpace(codigoCiudad) || 
             codigoCiudad.Equals(ValoresConstantes.NoAplica, StringComparison.OrdinalIgnoreCase)))
        {
            codigoCiudad = "QUITO";
        }
        
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            throw new InvalidOperationException("No se puede registrar: la ciudad del interviniente es requerida");
        }
    }

}
