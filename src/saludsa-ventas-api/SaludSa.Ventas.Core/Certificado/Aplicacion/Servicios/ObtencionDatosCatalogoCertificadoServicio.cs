using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio que resuelve datos de catálogos (tipo de contacto, ciudades) necesarios para el enriquecimiento de certificados
/// </summary>
public class ObtencionDatosCatalogoCertificadoServicio : IObtencionDatosCatalogoCertificadoServicio
{
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de obtención de datos de catálogo para certificados
    /// </summary>
    /// <param name="servicioCatalogos">Servicio para consultar catálogos vía gRPC</param>
    /// <param name="loggerEventGrid">Logger para registrar errores</param>
    public ObtencionDatosCatalogoCertificadoServicio(
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Guid?> ObtenerGuidTipoContactoAsync(
        string codigoTipoContacto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoContacto))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos
                .ObtenerCatalogoCompletoAsync("TIPO_CONTACTO", cancellationToken);

            if (catalogo == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoTipoContacto.Trim().ToUpperInvariant();
            var codigoSinGuion = codigoNormalizado.Replace("_", "");

            var detalle = catalogo.Variables
                .Where(v => v.EstaActiva)
                .OrderBy(v => v.Orden)
                .FirstOrDefault(v =>
                    string.Equals(v.CodigoVariable, codigoNormalizado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.CodigoVariable.Replace("_", ""), codigoSinGuion, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(v.Descripcion, codigoNormalizado, StringComparison.OrdinalIgnoreCase)
                    || (v.Descripcion != null && v.Descripcion.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase)));

            if (detalle?.IdCatalogoDetalles == null || detalle.IdCatalogoDetalles == Guid.Empty)
            {
                return null;
            }

            return detalle.IdCatalogoDetalles;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener GUID de tipo de contacto desde catálogos vía gRPC",
                ex);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ObtenerNombreCiudadAsync(
        string? codigoCiudad,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            var catalogo = await _servicioCatalogos
                .ObtenerCatalogoCompletoAsync("ciudades", cancellationToken);

            if (catalogo?.Variables == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            if (Guid.TryParse(codigoCiudad, out var guidCiudad))
            {
                var variablePorGuid = catalogo.Variables
                    .FirstOrDefault(v => v.EstaActiva && v.IdCatalogoDetalles == guidCiudad);

                if (variablePorGuid != null)
                {
                    return variablePorGuid.Descripcion;
                }
            }

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            var variable = catalogo.Variables
                .FirstOrDefault(v => v.EstaActiva &&
                    (v.CodigoVariable.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                     v.CodigoVariable.Replace("@", "").Replace("prm", "").Replace("_", "")
                         .Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase)));

            return variable?.Descripcion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombre de ciudad desde catálogo",
                ex);
            return null;
        }
    }
}
