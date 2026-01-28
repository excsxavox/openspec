using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para preparar datos de facturación
/// </summary>
public class PreparacionDatosFacturacionServicio : IPreparacionDatosFacturacionServicio
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IConversionCodigosAffinityServicio _conversionCodigosAffinityServicio;

    public PreparacionDatosFacturacionServicio(
        ILoggerPort loggerEventGrid,
        IConversionCodigosAffinityServicio conversionCodigosAffinityServicio)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _conversionCodigosAffinityServicio = conversionCodigosAffinityServicio ?? throw new ArgumentNullException(nameof(conversionCodigosAffinityServicio));
    }

    public async Task<DatosFacturacionAffinity?> PrepararDatosFacturacionAsync(
        Interviniente intervinienteFacturacion,
        CancellationToken cancellationToken = default)
    {
        // Convertir código de tipo de identificación
        var codigoIdentificacion = await ObtenerCodigoIdentificacionConFallbackAsync(
            intervinienteFacturacion.IdCatTipoIdentificacion, cancellationToken);

        // Convertir códigos de ubicación a IDs de Affinity
        // Si es GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        int? provinciaIdFacturacionNullable = null;
        
        if (!string.IsNullOrWhiteSpace(intervinienteFacturacion.IdCatProvincia))
        {
            if (Guid.TryParse(intervinienteFacturacion.IdCatProvincia, out var guidProvinciaFacturacion))
            {
                // Es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
                provinciaIdFacturacionNullable = await ObtenerIdAffinityProvinciaDesdeGuidAsync(
                    guidProvinciaFacturacion, cancellationToken);
            }
            else
            {
                // No es GUID, convertir como código normalmente
                provinciaIdFacturacionNullable = await _conversionCodigosAffinityServicio.ConvertirCodigoProvinciaAIdAffinityAsync(
                    intervinienteFacturacion.IdCatProvincia, cancellationToken);
            }
        }
        
        if (!provinciaIdFacturacionNullable.HasValue)
        {
            _loggerEventGrid.Warning(
                "No se pudo convertir código de provincia de facturación a ID de Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoProvincia, intervinienteFacturacion.IdCatProvincia ?? "null" },
                    { ClavesLogging.IdInterviniente, intervinienteFacturacion.IdIntervinientes.ToString() }
                });
            return null; // Si no se puede convertir, no incluir facturación
        }

        int? ciudadIdFacturacionNullable = null;
        
        if (!string.IsNullOrWhiteSpace(intervinienteFacturacion.IdCatCiudad))
        {
            if (Guid.TryParse(intervinienteFacturacion.IdCatCiudad, out var guidCiudadFacturacion))
            {
                // Es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
                ciudadIdFacturacionNullable = await ObtenerIdAffinityCiudadDesdeGuidAsync(
                    guidCiudadFacturacion, cancellationToken);
            }
            else
            {
                // No es GUID, convertir como código normalmente
                ciudadIdFacturacionNullable = await _conversionCodigosAffinityServicio.ConvertirCodigoCiudadAIdAffinityAsync(
                    intervinienteFacturacion.IdCatCiudad, provinciaIdFacturacionNullable.Value, cancellationToken);
            }
        }

        if (!ciudadIdFacturacionNullable.HasValue)
        {
            _loggerEventGrid.Warning(
                "No se pudo convertir código de ciudad de facturación a ID de Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCiudad, intervinienteFacturacion.IdCatCiudad ?? "null" },
                    { ClavesLogging.IdInterviniente, intervinienteFacturacion.IdIntervinientes.ToString() }
                });
            return null; // Si no se puede convertir, no incluir facturación
        }

        // Obtener datos de teléfono para facturación (puede no tener teléfono)
        string telefonoFacturacion = string.Empty;
        int tipoTelefonoIdFacturacion = 0;
        try
        {
            var datosTelefono = ObtenerDatosTelefono(intervinienteFacturacion);
            telefonoFacturacion = datosTelefono.Telefono;
            tipoTelefonoIdFacturacion = datosTelefono.TipoTelefonoId;
        }
        catch (InvalidOperationException)
        {
            // Si no tiene teléfono, continuar sin él
            telefonoFacturacion = string.Empty;
            tipoTelefonoIdFacturacion = 0;
        }
        
        // Convertir provincia del teléfono si existe
        int? provinciaTelefonoIdAffinity = null;
        if (!string.IsNullOrWhiteSpace(telefonoFacturacion) && tipoTelefonoIdFacturacion > 0)
        {
            // La provincia del teléfono generalmente es la misma que la provincia de facturación
            provinciaTelefonoIdAffinity = provinciaIdFacturacionNullable.Value;
        }

        // Determinar nombre y apellido (puede ser persona o empresa)
        var nombre = !string.IsNullOrWhiteSpace(intervinienteFacturacion.RazonSocial)
            ? intervinienteFacturacion.RazonSocial
            : intervinienteFacturacion.Nombres ?? string.Empty;
        
        // Affinity requiere que LastName siempre tenga un valor, incluso para empresas
        var apellido = !string.IsNullOrWhiteSpace(intervinienteFacturacion.RazonSocial)
            ? "-" // Si es empresa, usar "-" como valor por defecto para cumplir con el requerimiento de Affinity
            : (!string.IsNullOrWhiteSpace(intervinienteFacturacion.Apellidos) 
                ? intervinienteFacturacion.Apellidos 
                : "-"); // Si no hay apellido, usar "-" como valor por defecto

        return new DatosFacturacionAffinity(
            codigoIdentificacion,
            intervinienteFacturacion.NumeroIdentificacion ?? string.Empty,
            nombre,
            apellido,
            ciudadIdFacturacionNullable.Value,
            intervinienteFacturacion.Direccion ?? string.Empty,
            intervinienteFacturacion.CorreoElectronico ?? string.Empty,
            provinciaTelefonoIdAffinity,
            telefonoFacturacion);
    }

    private async Task<string> ObtenerCodigoIdentificacionConFallbackAsync(
        string? tipoIdentificacion,
        CancellationToken cancellationToken)
    {
        var codigoIdentificacion = ValoresAdicionales.Cedula;
        
        if (!string.IsNullOrWhiteSpace(tipoIdentificacion))
        {
            var codigoIdentificacionObtenido = await _conversionCodigosAffinityServicio.ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                tipoIdentificacion, cancellationToken);
            
            if (!string.IsNullOrWhiteSpace(codigoIdentificacionObtenido))
            {
                codigoIdentificacion = codigoIdentificacionObtenido;
            }
        }

        return codigoIdentificacion;
    }

    private static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        // Priorizar celular sobre teléfono fijo
        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        throw new InvalidOperationException("No se puede obtener teléfono: el interviniente no tiene celular ni teléfono");
    }

    private async Task<int?> ObtenerIdAffinityProvinciaDesdeGuidAsync(
        Guid guidProvincia,
        CancellationToken cancellationToken)
    {
        return await _conversionCodigosAffinityServicio.ObtenerIdAffinityProvinciaDesdeGuidAsync(
            guidProvincia, cancellationToken);
    }

    private async Task<int?> ObtenerIdAffinityCiudadDesdeGuidAsync(
        Guid guidCiudad,
        CancellationToken cancellationToken)
    {
        return await _conversionCodigosAffinityServicio.ObtenerIdAffinityCiudadDesdeGuidAsync(
            guidCiudad, cancellationToken);
    }

}
